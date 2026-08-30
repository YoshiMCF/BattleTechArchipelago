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

namespace BattleTechArchipelago;

public static class ArchipelagoBridge {

	private static ArchipelagoSession _session;
	public static ItemsHandler itemsHandler { get; private set; }
	public static ChecksHandler checksHandler { get; private set; }
	private static Dictionary<string, object> _slotData; // TODO clear when leaving a game

	const string GAME_NAME = "BATTLETECH";

	private static Uri _uri;
	private static string _username;
	private static string _password;

	public static bool CreateSession(string serverUrl, uint port, string username, string password) {
		Uri uri = new Uri($"{serverUrl}:{port}");
		Main.Log.Log($"Creating session {uri}");

		_session = ArchipelagoSessionFactory.CreateSession(uri);
		if (_session == null) {
			Main.Log.LogError("Failed to create Archipelago session");
			return false;
		}

		_uri = uri;
		_username = username;
		_password = password;

		CreateHandlers();
		SubscribeToArchipelagoCallbacks();

		Main.Log.Log($"Connecting and logging in as {username}");

		LoginResult result = _session.TryConnectAndLogin(GAME_NAME, username, ItemsHandlingFlags.AllItems, password: password);
		Main.Log.Log(result.Successful ? "Login succeeded" : "Login failed");

		if (result.Successful) {
			_slotData = _session.DataStorage.GetSlotData();
			itemsHandler.SetupInitialState();
		}

		return result.Successful;
	}

	public static void WriteSaveState(SaveState saveState) {
		saveState.serverUri = _uri.ToString();
		saveState.username = _username;
		saveState.password = _password;
		itemsHandler.WriteSaveState(saveState);
		checksHandler.WriteSaveState(saveState);
	}

	public static void ReadSaveState(SaveState saveState) {
		_uri = new Uri(saveState.serverUri);
		_username = saveState.username;
		_password = saveState.password;
		Main.Log.Log($"Creating session from savegame {_uri}");

		_session = ArchipelagoSessionFactory.CreateSession(_uri);
		if (_session == null)
			Main.Log.LogError($"Failed to create Archipelago session");

		CreateHandlers(saveState);
		if (_session != null)
			SubscribeToArchipelagoCallbacks();

		Main.Log.Log($"Reconnecting and logging in as {_username}");
		LoginResult result = _session.TryConnectAndLogin(GAME_NAME, _username, ItemsHandlingFlags.AllItems, password: _password);

		if (result.Successful)
			_slotData = _session.DataStorage.GetSlotData();

		Main.Log.Log(result.Successful ? "Reconnect succeeded" : "Reconnect failed");
		// TODO periodically check if we're still connected and if not, reconnect?
	}

	private static void CreateHandlers(SaveState saveState = null) {
		if (itemsHandler != null)
			UnityEngine.Object.Destroy(itemsHandler.gameObject);
		if (checksHandler != null)
			UnityEngine.Object.Destroy(checksHandler.gameObject);

		itemsHandler = ItemsHandler.Initialize(saveState);
		checksHandler = ChecksHandler.Initialize(saveState);
	}

	#region Callbacks
	private static void SubscribeToArchipelagoCallbacks() {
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

	private static void OnErrorReceived(Exception e, string message) {
		Main.Log.LogWarning($"Error received: {message}\n{e}");
	}

	private static void OnPacketReceived(ArchipelagoPacketBase packet) {
		Main.Log.LogDebug($"Packet received: {packet}");
	}

	private static void OnPacketSent(ArchipelagoPacketBase[] packets) {
		string packetsStr = string.Join("\n", (object[])packets);
		Main.Log.LogDebug($"Sent {packets.Length} packets: {packetsStr}");
	}

	private static void OnSocketClosed(string reason) {
		Main.Log.Log($"Socket closed: {reason}");
	}

	private static void OnSocketOpened() {
		Main.Log.Log($"Socket opened");
	}

	private static void OnItemReceived(ReceivedItemsHelper items) {
		ItemInfo item = items.DequeueItem();
		Main.Log.Log($"Received item: {item.ItemName}");

		itemsHandler.OnItemReceived(item);
	}

	private static void OnCheckedLocationsUpdated(ReadOnlyCollection<long> newCheckedLocations) {
		string locationsStr = string.Join(", ", newCheckedLocations);
		Main.Log.Log($"Checked locations updated: [{locationsStr}]");
	}

	private static void OnMessageReceived(LogMessage message) {
		Main.Log.Log($"Message received: {message}");
	}
	#endregion

	#region Locations
	public static void CompleteLocationCheck(long locationId) {
		Main.Log.Log($"Completed location check: {locationId}");
		_session.Locations.CompleteLocationChecks(locationId);
	}

	public static void ScoutLocation(long locationId) {
		Main.Log.Log($"Scouting location {locationId}");
		// _session.Locations.ScoutLocationsAsync(); // TODO async message queue
		throw new System.NotImplementedException();
	}
	#endregion

	// TODO death link

	public static void GetSaveData(out string serverUri, out string username, out string password) {
		serverUri = _uri.ToString();
		username = _username;
		password = _password;
		// TODO slot data
	}

	#region Slot Data
	public readonly record struct ProgressiveItemData(int min, int max, int increment); // TODO fix editorconfig

	// Json works in int64s and doubles, not ints and floats
	public static T GetSlotData<T>(string key) {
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

	public static int GetSlotDataInt(string key) => Convert.ToInt32(GetSlotData<long>(key));
	public static float GetSlotDataFloat(string key) => Convert.ToSingle(GetSlotData<double>(key));
	public static string GetSlotDataString(string key) => GetSlotData<string>(key);

	public static ProgressiveItemData GetProgressiveItemData(string minKey, string maxKey, string incrementKey) {
		return new ProgressiveItemData(GetSlotDataInt(minKey), GetSlotDataInt(maxKey), GetSlotDataInt(incrementKey));
	}

	public static ProgressiveItemData GetLanceTonnageData() {
		const string MIN = "min_lance_tonnage";
		const string MAX = "max_lance_tonnage";
		const string INC = "lance_tonnage_increment";
		return GetProgressiveItemData(MIN, MAX, INC);
	}

	public static ProgressiveItemData GetMechSlotTonnageData(int slot) {
		Assert.IsTrue(0 < slot && slot < 4); // TODO MECHS_PER_LANCE global

		string slotStr = (slot + 1).ToString(CultureInfo.InvariantCulture);
		string min = $"min_mech_slot_{slotStr}_tonnage";
		string max = $"max_mech_slot_{slotStr}_tonnage";
		string inc = $"mech_slot_{slotStr}_tonnage_increment";

		return GetProgressiveItemData(min, max, inc);
	}
	#endregion
}
