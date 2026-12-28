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
using Archipelago.MultiClient.Net.Packets;
using System.Net.WebSockets;
using BattleTech;
using Archipelago.Newtonsoft.Json.Linq;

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
	private readonly Dictionary<long, SerializableItemInfo> _scoutedLocations = new Dictionary<long, SerializableItemInfo>();
	public IReadOnlyDictionary<long, SerializableItemInfo> scoutedLocations { get { return _scoutedLocations; } }
	// The AP library only supports one scout request in flight at a time. Additional requests get stored here until we hear back.
	private readonly List<long> _pendingScoutRequestIds = new List<long>();
	// Scout requests that are currently in flight, for error checking
	private readonly List<long> _inFlightScoutRequestIds = new List<long>();

	const string GAME_NAME = "BATTLETECH";

	[JsonProperty]
	private Uri _uri;
	[JsonProperty]
	private string _username;
	[JsonProperty]
	internal string _password; // internal so RedactPasswordContractResolver can redact it

	private readonly record struct TaskCallback(IAsyncResult task, Action<IAsyncResult> onTaskComplete);
	private readonly List<TaskCallback> _asyncTasks = new List<TaskCallback>();

	private const int MAX_RECONNECT_BACKOFF_POWER = 3;
	private static readonly float MIN_RECONNECT_TIMESPAN_SECONDS = 60.0f / (Mathf.Pow(2.0f, MAX_RECONNECT_BACKOFF_POWER));
	private DateTime _lastReconnectAttemptTimestamp; // Don't use Time.realtimeSinceStartup, that doesn't run while minimized
	private int _reconnectAttemptCount;
	private ConnectionNotification _connectionNotification;
	private bool _isLoggedIn;
	public bool isConnected {  get { return _session.Socket.Connected && _isLoggedIn; } }

	static ArchipelagoBridge() {
		// Archipelago.MultiClient.Net.ArchipelagoSession.ArchipelagoConnectionTimeoutInSeconds is 4
		// Make sure we give at least enough time to connect and login
		Assert.IsTrue(MIN_RECONNECT_TIMESPAN_SECONDS > 4.0f * 2.0f);
	}

	public static ArchipelagoBridge Create() {
		GameObject go = new GameObject(nameof(BattleTechArchipelago),
			[typeof(ArchipelagoBridge), typeof(ItemsHandler), typeof(LocationsHandler), typeof(ConnectionNotification)]);
		DontDestroyOnLoad(go);
		instance = go.GetComponent<ArchipelagoBridge>();
		instance.itemsHandler = go.GetComponent<ItemsHandler>();
		instance.locationsHandler = go.GetComponent<LocationsHandler>();
		instance._connectionNotification = go.GetComponent<ConnectionNotification>();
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

		// The optional version arg to TryConnectAndLogin is the AP protocol version, not APWorld or client mod version.
		LoginResult result = bridge._session.TryConnectAndLogin(GAME_NAME, username, ItemsHandlingFlags.AllItems, password: password);

		if (result.Successful) {
			Main.Log.Log("Login succeeded");
			bridge._isLoggedIn = true;
			bridge.GetSlotData();
			bridge._lastReconnectAttemptTimestamp = DateTime.Now;
			bridge._reconnectAttemptCount = 0;
			bridge._connectionNotification.connectionStatus = ConnectionStatus.Connected;
		} else {
			string[] errors = ((LoginFailure)result).Errors;
			Main.Log.Log($"Login failed: {string.Join(" ", errors)}");
			Destroy(bridge.gameObject);
		}

		return result.Successful;
	}

	public void OnDeserializationComplete() {
		Main.Log.Log($"Creating session from savegame {_uri}");

		_session = ArchipelagoSessionFactory.CreateSession(_uri);
		if (_session == null) {
			Main.Log.LogError($"Failed to create Archipelago session");
			locationsHandler.OnDeserializationComplete();
			return;
		}

		SubscribeToArchipelagoCallbacks();

		Main.Log.Log($"Reconnecting and logging in as {_username}");
		// The optional version arg to TryConnectAndLogin is the AP protocol version, not APWorld or client mod version.
		LoginResult result = _session.TryConnectAndLogin(GAME_NAME, _username, ItemsHandlingFlags.AllItems, password: _password);

		if (result.Successful) {
			Main.Log.Log($"Login succeeded");
			_isLoggedIn = true;
			GetSlotData();

			// Locations may have been completed then saved while offline
			long[] checkedLocations = new long[locationsHandler.checkedLocations.Count];
			locationsHandler.checkedLocations.CopyTo(checkedLocations);
			_session.Locations.CompleteLocationChecks(checkedLocations);
		} else {
			string[] errors = ((LoginFailure)result).Errors;
			Main.Log.Log($"Login failed: {string.Join(" ", errors)}");
		}

		_lastReconnectAttemptTimestamp = DateTime.Now;
		_reconnectAttemptCount = 0;
		_connectionNotification.connectionStatus = ConnectionStatus.Connected;

		locationsHandler.OnDeserializationComplete();
	}

	void Update() {
		if (isConnected && _inFlightScoutRequestIds.Count == 0 && _pendingScoutRequestIds.Count > 0) {
			string locStr = string.Join(", ", _pendingScoutRequestIds);
			Main.Log.Log($"Scouting locations {locStr}");

			Task<Dictionary<long, ScoutedItemInfo>> task = _session.Locations.ScoutLocationsAsync(_pendingScoutRequestIds.ToArray());
			_asyncTasks.Add(new TaskCallback(task, OnScoutLocationComplete));

			_inFlightScoutRequestIds.AddRange(_pendingScoutRequestIds);
			_pendingScoutRequestIds.Clear();
		}

		for (int i = _asyncTasks.Count - 1; i >= 0; --i) {
			if (_asyncTasks[i].task.IsCompleted) {
				_asyncTasks[i].onTaskComplete(_asyncTasks[i].task);
				_asyncTasks.RemoveAt(i);
			}
		}

		CheckConnectionStatus();
	}

	private void CheckConnectionStatus() {
		if (isConnected)
			return;

		_isLoggedIn = false;

		if (_connectionNotification.connectionStatus == ConnectionStatus.Connected)
			_connectionNotification.connectionStatus = ConnectionStatus.Disconnected;
		if (GetTimeUntilReconnect() <= 0.0f)
			TryReconnect();
	}

	public float GetTimeUntilReconnect() {
		DateTime nextReconnectTimestamp = _lastReconnectAttemptTimestamp + TimeSpan.FromSeconds(
			MIN_RECONNECT_TIMESPAN_SECONDS * Mathf.Pow(2.0f, Mathf.Min(_reconnectAttemptCount, MAX_RECONNECT_BACKOFF_POWER)));

		return (float)(nextReconnectTimestamp - DateTime.Now).TotalSeconds;
	}

	public void TryReconnect() {
		_lastReconnectAttemptTimestamp = DateTime.Now;
		++_reconnectAttemptCount;

		Main.Log.Log($"Attempting to reconnect at {_lastReconnectAttemptTimestamp}, attempt {_reconnectAttemptCount}");

		// Websockets cannot be reused, so a whole new session must be created.
		_session = ArchipelagoSessionFactory.CreateSession(_uri);
		if (_session == null) {
			Main.Log.LogError($"Failed to create Archipelago session");
			_connectionNotification.connectionStatus = ConnectionStatus.Disconnected;
			return;
		}

		SubscribeToArchipelagoCallbacks();

		Main.Log.Log($"Reconnecting and logging in as {_username}");
		_asyncTasks.Add(new TaskCallback(_session.ConnectAsync(), OnConnectAsyncComplete));

		_connectionNotification.connectionStatus = ConnectionStatus.Connecting;
	}

	private void OnConnectAsyncComplete(IAsyncResult result) {
		Task<RoomInfoPacket> task = (Task<RoomInfoPacket>)result;
		if (task.IsFaulted || task.IsCanceled) {
			Main.Log.LogException($"Reconnect failed", task.Exception);
			_connectionNotification.connectionStatus = ConnectionStatus.Disconnected;
			return;
		}

		Main.Log.Log($"Reconnect successful, attempting to login");
		_asyncTasks.Add(new TaskCallback(_session.LoginAsync(GAME_NAME, _username, ItemsHandlingFlags.AllItems, password: _password),
			OnLoginAsyncComplete));

		_connectionNotification.connectionStatus = ConnectionStatus.LoggingIn;
	}

	private void OnLoginAsyncComplete(IAsyncResult result) {
		Task<LoginResult> task = (Task<LoginResult>)result;
		if (task.IsFaulted || task.IsCanceled) {
			Main.Log.LogException($"Relogin failed", task.Exception);
			_connectionNotification.connectionStatus = ConnectionStatus.Disconnected;
			return;
		}

		if (task.Result.Successful) {
			Main.Log.Log($"Relogin succeeded");
			_isLoggedIn = true;
			long[] checkedLocations = new long[locationsHandler.checkedLocations.Count];
			locationsHandler.checkedLocations.CopyTo(checkedLocations);
			_session.Locations.CompleteLocationChecks(checkedLocations);

			_pendingScoutRequestIds.AddRange(_inFlightScoutRequestIds);
			_inFlightScoutRequestIds.Clear();

			_connectionNotification.connectionStatus = ConnectionStatus.Connected;
		} else {
			string[] errors = ((LoginFailure)task.Result).Errors;
			Main.Log.Log($"Relogin failed: {string.Join(" ", errors)}");
			_connectionNotification.connectionStatus = ConnectionStatus.Disconnected;
		}
	}

	private void GetSlotData() {
		_slotData = _session.DataStorage.GetSlotData();
		string dataStr = string.Join(", ", _slotData);
		Main.Log.Log($"Slot data: {dataStr}");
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
		if (e is WebSocketException)
			// Not recoverable without reconnecting.
			_isLoggedIn = false;

		if (message == "Unable to connect to the remote server") {
			Main.Log.LogWarning($"Error received: {message}");
			if (e.InnerException != null)
				Main.Log.LogWarning($"\t{e.InnerException.Message}");
		} else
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
		_isLoggedIn = false;
		Main.Log.Log($"Socket closed: {reason}");
	}

	private void OnSocketOpened() {
		Main.Log.Log($"Socket opened");
	}

	private void OnItemReceived(ReceivedItemsHelper items) {
		int index = items.Index;
		ItemInfo item = items.DequeueItem();

		Main.Log.Log($"Received item {index}: {item.ItemName}");

		itemsHandler.OnItemReceived(item, index);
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
		if (isConnected)
			_session.Locations.CompleteLocationChecks(locationId);
	}

	public void ScoutLocation(long locationId) {
		if (_scoutedLocations.ContainsKey(locationId)) {
			Main.Log.LogWarning($"Already found {locationId}");
			return;
		}

		if (_pendingScoutRequestIds.Contains(locationId) || _inFlightScoutRequestIds.Contains(locationId)) {
			Main.Log.LogWarning($"Already requested scout of {locationId}");
			return;
		}

		_pendingScoutRequestIds.Add(locationId);
		Main.Log.Log($"Queued id {locationId} to be scouted");
	}

	private void OnScoutLocationComplete(IAsyncResult result) {
		_inFlightScoutRequestIds.Clear();

		Task<Dictionary<long, ScoutedItemInfo>> task = (Task<Dictionary<long, ScoutedItemInfo>>)result;

		if (task.IsFaulted) {
			Main.Log.LogException($"Scout location failed", task.Exception);
			return;
		}

		foreach (KeyValuePair<long, ScoutedItemInfo> kvp in task.Result) {
			Main.Log.Log($"Scout location complete. {kvp.Key} => {kvp.Value.Player.Name} {kvp.Value.ItemDisplayName}");
			_scoutedLocations.Add(kvp.Key, kvp.Value.ToSerializable());
		}
	}
	#endregion

	// TODO death link

	#region Slot Data
	// Json works in int64s and doubles, not ints and floats
	// String must be something in worlds/battletech/world.py's fill_slot_data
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

	public bool GetSlotDataBool(string key) => GetSlotData<long>(key) != 0;
	public int GetSlotDataInt(string key) => Convert.ToInt32(GetSlotData<long>(key));
	public float GetSlotDataFloat(string key) => Convert.ToSingle(GetSlotData<double>(key));
	public string GetSlotDataString(string key) => GetSlotData<string>(key);

	public IDictionary<string, JToken> GetSlotDataMap(string key) {
		if (!_slotData.TryGetValue(key, out object result)) {
			Main.Log.LogError($"No slot data found for key {key}");
			return null;
		}

		if (result is not JObject) {
			Main.Log.LogError($"Slot data for key {key} is {result} ({result.GetType()}), expected {typeof(JObject)}");
			return null;
		}

		return (JObject)result;
	}

	public long GetSlotDataMapValue(string key, long innerKey) {
		IDictionary<string, JToken> innerDict = GetSlotDataMap(key);
		if (innerDict == null)
			return 0;

		string innerKeyStr = innerKey.ToString(CultureInfo.InvariantCulture);
		if (!innerDict.TryGetValue(innerKeyStr, out JToken result)) {
			Main.Log.LogError($"No slot data found for key {key}.{innerKeyStr}");
			return 0;
		}

		// An expression of type 'JToken' cannot be handled by a pattern of type 'long'.
		//if (result is not long) {
		if (result.Type != JTokenType.Integer) {
			Main.Log.LogError($"Slot data for key {key}.{innerKeyStr} is {result.Type}, expected {JTokenType.Integer}");
			return 0;
		}

		return (long)result;
	}

	public int GetDynamicLocationCount(long locationId) => (int)GetSlotDataMapValue("dynamic_location_counts", locationId);
	public int GetContractDifficulty(long contractId) => (int)GetSlotDataMapValue("contract_difficulties", contractId);
	// How many times does a single type of contract need to be completed before awarding that location?
	// This is separate from GetDynamicLocationCount, which returns how many different difficulty + count pairs will award location checks
	// for a given contract type
	public int GetContractCount(long contractId) => (int)GetSlotDataMapValue("contract_counts", contractId);

	public int GetStartingMechSlotTonnage(int slot) {
		Assert.IsTrue(0 <= slot && slot < Constants.MECHS_PER_LANCE);
		string slotStr = (slot + 1).ToString(CultureInfo.InvariantCulture);
		return GetSlotDataInt($"mech_slot_{slotStr}_starting_tonnage");
	}
	public int GetStartingLanceTonnage() => GetSlotDataInt("lance_starting_tonnage");
	public bool AutoScoutArgoLocations() => GetSlotDataBool("auto_scout_argo_locations");
	public bool AutoScoutSalvageLocations() => GetSlotDataBool("auto_scout_salvage_locations");
	public bool AutoScoutShopLocations() => GetSlotDataBool("auto_scout_shop_locations");
	public float GetSalvageDropChance() => GetSlotDataInt("ap_salvage_drop_chance") / 100.0f;
	public int GetSecondaryObjectivesPerReward() => GetSlotDataInt("secondary_objectives_per_reward");
	public int GetCashRewardAmount() => GetSlotDataInt("cash_reward_amount");
	public int GetShopLocationCost() => GetSlotDataInt("shop_location_cost");
	public int GetPilotXPRewardAmount() => GetSlotDataInt("pilot_xp_reward_amount");
	public int GetMoraleRewardAmount() => GetSlotDataInt("morale_reward_amount");
	public int GetHighSpiritsRewardDuration() => GetSlotDataInt("high_spirits_reward_duration");
	public int GetTechPointsRewardAmount() => GetSlotDataInt("tech_points_reward_amount");
	public int GetMedPointsRewardAmount() => GetSlotDataInt("med_points_reward_amount");
	public int GetXPPerDayRewardAmount() => GetSlotDataInt("xp_per_day_reward_amount");
	public int GetXPCapRewardAmount() => GetSlotDataInt("xp_cap_reward_amount");
	public float GetArgoDriveSpeedMultiplier() => (100 - GetSlotDataInt("argo_drive_speed_multiplier")) / 100.0f;
	public int GetSalvageLocationCount() => GetDynamicLocationCount(SalvageUtils.MIN_SALVAGE_ID);
	public int GetSecondaryObjectiveLocationCount() => GetDynamicLocationCount(LocationsHandler.MIN_SECONDARY_OBJECTIVES_LOCATION_ID);
	#endregion
}
