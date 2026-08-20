using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using Archipelago.MultiClient.Net.MessageLog.Messages;
using Archipelago.MultiClient.Net.Models;
using Archipelago.Newtonsoft.Json;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Reflection;

namespace BattleTechArchipelago;

public static class ArchipelagoBridge {

	private static ArchipelagoSession _session;
	private static ItemsHandler itemsHandler { get; set; }
	internal static ChecksHandler checksHandler { get; private set; }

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

	public static void GetSaveData(out string serverUri, out string username, out string password) {
		serverUri = _uri.ToString();
		username = _username;
		password = _password;
	}


	// TODO death link
}
