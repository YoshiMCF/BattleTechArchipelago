using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using Archipelago.MultiClient.Net.MessageLog.Messages;
using Archipelago.MultiClient.Net.Models;
using Archipelago.Newtonsoft.Json;
using UnityEngine.Assertions;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Reflection;
using System.Globalization;
using UnityEngine;
using System.Threading.Tasks;

namespace BattleTechArchipelago;

[JsonObject(MemberSerialization.OptIn)]
public class ArchipelagoBridge : MonoBehaviour {

	public static ArchipelagoBridge instance { get; private set; }

	private ArchipelagoSession _session;
	[JsonProperty]
	public ItemsHandler itemsHandler { get; private set; }
	[JsonProperty]
	public LocationsHandler locationsHandler { get; private set; }
	[JsonProperty]
	private Dictionary<string, object> _slotData;
	[JsonProperty]
	private readonly Dictionary<long, ScoutedItemInfo> _scoutedLocations = new Dictionary<long, ScoutedItemInfo>();
	public IReadOnlyDictionary<long, ScoutedItemInfo> scoutedLocations { get { return _scoutedLocations; } }

	const string GAME_NAME = "BATTLETECH";

	[JsonProperty]
	private Uri _uri;
	[JsonProperty]
	private string _username;
	[JsonProperty]
	internal string _password; // internal so RedactPasswordContractResolver can redact it

	private readonly record struct TaskCallback(IAsyncResult task, long locationId, Action<IAsyncResult> onTaskComplete);
	private readonly List<TaskCallback> _asyncTasks = new List<TaskCallback>();

	public static ArchipelagoBridge Create() {
		GameObject go = new GameObject(nameof(BattleTechArchipelago), [typeof(ArchipelagoBridge), typeof(ItemsHandler), typeof(LocationsHandler)]);
		DontDestroyOnLoad(go);
		instance = go.GetComponent<ArchipelagoBridge>();
		instance.itemsHandler = go.GetComponent<ItemsHandler>();
		instance.locationsHandler = go.GetComponent<LocationsHandler>();
		return instance;
	}

	public static bool CreateForNewGame(string serverUrl, uint port, string username, string password) {
		ArchipelagoBridge bridge = Create();
		bridge._uri = new Uri($"{serverUrl}:{port}");
		Main.Log.Log($"Creating session {bridge._uri}");

		bridge._session = ArchipelagoSessionFactory.CreateSession(bridge._uri);
		if (bridge._session == null) {
			Main.Log.LogError("Failed to create Archipelago session");
			Destroy(bridge.gameObject);
			return false;
		}

		bridge._username = username;
		bridge._password = password;

		bridge.SubscribeToArchipelagoCallbacks();

		Main.Log.Log($"Connecting and logging in as {username}");

		LoginResult result = bridge._session.TryConnectAndLogin(GAME_NAME, username, ItemsHandlingFlags.AllItems, password: password);
		Main.Log.Log(result.Successful ? "Login succeeded" : "Login failed");

		if (result.Successful) {
			bridge.GetSlotData();
			bridge.itemsHandler.SetupInitialState();
		} else
			Destroy(bridge.gameObject);

		return result.Successful;
	}

	public void OnDeserializationComplete() {
		Main.Log.Log($"Creating session from savegame {_uri}");

		_session = ArchipelagoSessionFactory.CreateSession(_uri);
		if (_session == null)
			Main.Log.LogError($"Failed to create Archipelago session");
		else
			SubscribeToArchipelagoCallbacks();

		Main.Log.Log($"Reconnecting and logging in as {_username}");
		LoginResult result = _session.TryConnectAndLogin(GAME_NAME, _username, ItemsHandlingFlags.AllItems, password: _password);

		if (result.Successful)
			_slotData = _session.DataStorage.GetSlotData();

		Main.Log.Log(result.Successful ? "Reconnect succeeded" : "Reconnect failed");
		// TODO periodically check if we're still connected and if not, reconnect?

		locationsHandler.OnDeserializationComplete();
	}

	void Update() {
		for (int i = _asyncTasks.Count - 1; i >= 0; --i) {
			if (_asyncTasks[i].task.IsCompleted) {
				_asyncTasks[i].onTaskComplete(_asyncTasks[i].task);
				_asyncTasks.RemoveAt(i);
			}
		}
	}

	private void GetSlotData() {
		_slotData = _session.DataStorage.GetSlotData();
	}

	#region Callbacks
	private void SubscribeToArchipelagoCallbacks() {
		Main.Log.Log("Subscribing to callbacks");

		_session.Socket.ErrorReceived += OnErrorReceived;
		_session.Socket.PacketReceived += OnPacketReceived;
		_session.Socket.PacketsSent += OnPacketSent;
		_session.Socket.SocketClosed += OnSocketClosed;
		_session.Socket.SocketOpened += OnSocketOpened;

		_session.Items.ItemReceived += OnItemReceived;

		_session.Locations.CheckedLocationsUpdated += OnCheckedLocationsUpdated;

		_session.MessageLog.OnMessageReceived += OnMessageReceived;
	}

	private void OnErrorReceived(Exception e, string message) {
		Main.Log.LogWarning($"Error received: {message}\n{e}");
	}

	private void OnPacketReceived(ArchipelagoPacketBase packet) {
		Main.Log.LogDebug($"Packet received: {packet}");
	}

	private void OnPacketSent(ArchipelagoPacketBase[] packets) {
		string packetsStr = string.Join("\n", (object[])packets);
		Main.Log.LogDebug($"Sent {packets.Length} packets: {packetsStr}");
	}

	private void OnSocketClosed(string reason) {
		Main.Log.Log($"Socket closed: {reason}");
	}

	private void OnSocketOpened() {
		Main.Log.Log($"Socket opened");
	}

	private void OnItemReceived(ReceivedItemsHelper items) {
		ItemInfo item = items.DequeueItem();
		Main.Log.Log($"Received item: {item.ItemName}");

		itemsHandler.OnItemReceived(item);
	}

	private void OnCheckedLocationsUpdated(ReadOnlyCollection<long> newCheckedLocations) {
		string locationsStr = string.Join(", ", newCheckedLocations);
		Main.Log.Log($"Checked locations updated: [{locationsStr}]");
	}

	private void OnMessageReceived(LogMessage message) {
		Main.Log.Log($"Message received: {message}");
	}
	#endregion

	#region Locations
	public void CompleteLocationCheck(long locationId) {
		Main.Log.Log($"Completed location check: {locationId}");
		_session.Locations.CompleteLocationChecks(locationId);
	}

	public void ScoutLocation(long locationId) {
		if (_scoutedLocations.ContainsKey(locationId)) {
			Main.Log.LogWarning($"Already found {locationId}");
			return;
		}

		foreach (TaskCallback callback in _asyncTasks) {
			if (callback.locationId == locationId) {
				Main.Log.LogDebug($"Already looking for {locationId}");
				return;
			}
		}

		Main.Log.Log($"Scouting location {locationId}");

		Task<Dictionary<long, ScoutedItemInfo>> task = _session.Locations.ScoutLocationsAsync(locationId);
		_asyncTasks.Add(new TaskCallback(task, locationId, OnScoutLocationComplete));
	}

	private void OnScoutLocationComplete(IAsyncResult result) {
		Task<Dictionary<long, ScoutedItemInfo>> task = (Task<Dictionary<long, ScoutedItemInfo>>)result;
		if (task.IsFaulted) {
			Main.Log.LogException($"Scout location failed", task.Exception);
			return;
		}

		foreach (KeyValuePair<long, ScoutedItemInfo> kvp in task.Result)
			_scoutedLocations.Add(kvp.Key, kvp.Value);
	}
	#endregion

	// TODO death link

	#region Slot Data
	public readonly record struct ProgressiveItemData(int min, int max, int increment); // TODO fix editorconfig

	// Json works in int64s and doubles, not ints and floats
	public T GetSlotData<T>(string key) {
		if (!_slotData.TryGetValue(key, out object result)) {
			Main.Log.LogError($"No slot data found for key {key}");
			return default;
		}

		if (result is not T) {
			Main.Log.LogError($"Slot data for key {key} is {result} ({result.GetType()}), expected {typeof(T)}");
			return default;
		}

		return (T)result;
	}

	public int GetSlotDataInt(string key) => Convert.ToInt32(GetSlotData<long>(key));
	public float GetSlotDataFloat(string key) => Convert.ToSingle(GetSlotData<double>(key));
	public string GetSlotDataString(string key) => GetSlotData<string>(key);

	public ProgressiveItemData GetProgressiveItemData(string minKey, string maxKey, string incrementKey) {
		return new ProgressiveItemData(GetSlotDataInt(minKey), GetSlotDataInt(maxKey), GetSlotDataInt(incrementKey));
	}

	public ProgressiveItemData GetLanceTonnageData() {
		const string MIN = "min_lance_tonnage";
		const string MAX = "max_lance_tonnage";
		const string INC = "lance_tonnage_increment";
		return GetProgressiveItemData(MIN, MAX, INC);
	}

	public ProgressiveItemData GetMechSlotTonnageData(int slot) {
		Assert.IsTrue(0 < slot && slot < 4); // TODO MECHS_PER_LANCE global

		string slotStr = (slot + 1).ToString(CultureInfo.InvariantCulture);
		string min = $"min_mech_slot_{slotStr}_tonnage";
		string max = $"max_mech_slot_{slotStr}_tonnage";
		string inc = $"mech_slot_{slotStr}_tonnage_increment";

		return GetProgressiveItemData(min, max, inc);
	}
	#endregion
}
