using BattleTech;
using UnityEngine;
using UnityEngine.Assertions;

namespace BattleTechArchipelago;

public enum ConnectionStatus {
	NoConnectionRequested, // e.g. main menu
	Connecting,
	LoggingIn,
	Connected,
	Disconnected
}

public class ConnectionNotification : MonoBehaviour {

	public ConnectionStatus connectionStatus = ConnectionStatus.LoggingIn;

	private static readonly int WINDOW_ID = nameof(ConnectionNotification).GetHashCode();
	private const int FONT_SIZE = 20;
	private const float ROW_HEIGHT = FONT_SIZE * 1.5f;
	private const float WINDOW_WIDTH = 200.0f;
	private const float WINDOW_HORIZONTAL_MARGIN = 20.0f;
	private const float WINDOW_USABLE_SPACE = WINDOW_WIDTH - WINDOW_HORIZONTAL_MARGIN * 2.0f;
	private static readonly Rect WINDOW_TEXT_RECT = new Rect(WINDOW_HORIZONTAL_MARGIN, ROW_HEIGHT, WINDOW_USABLE_SPACE, ROW_HEIGHT * 2.0f);
	private static readonly Rect WINDOW_PORT_RECT = new Rect(WINDOW_HORIZONTAL_MARGIN, ROW_HEIGHT * 3.0f, WINDOW_USABLE_SPACE, ROW_HEIGHT);
	private static readonly Rect WINDOW_BUTTON_RECT = new Rect(WINDOW_HORIZONTAL_MARGIN, ROW_HEIGHT * 4.5f, WINDOW_USABLE_SPACE, ROW_HEIGHT);
	private const float FADE_DURATION = 3.0f;

	private Rect _windowRect;
	private float _alpha;
	private GUIStyle _labelStyle = new GUIStyle();

	void Awake() {
		// Use Camera.main.pixelHeight|Width instead of Screen?
		float windowWidth = WINDOW_WIDTH;
		float windowHeight = ROW_HEIGHT * 6f;
		float windowX = Screen.width - windowWidth;
		float windowY = Screen.height / 3.0f;
		_windowRect = new Rect(windowX, windowY, windowWidth, windowHeight);
	}

	void OnGUI() {
		if (connectionStatus == ConnectionStatus.NoConnectionRequested) {
			_alpha = 0.0f;
			return;
		}

		if (connectionStatus == ConnectionStatus.Connected) {
			_alpha -= Time.deltaTime / FADE_DURATION;
			if (_alpha <= 0.0f)
				return;
		} else
			_alpha = 1.0f;

		GUI.skin.window.padding.top = FONT_SIZE;
		GUI.color = GUI.color with { a = _alpha };
		GUI.contentColor = Color.white with { a = _alpha };
		GUI.backgroundColor = Color.black with { a = _alpha };
		_windowRect = GUI.Window(WINDOW_ID, _windowRect, OnWindow, "Archipelago");
	}

	private void OnWindow(int windowId) {
		GUI.DragWindow(new Rect(0.0f, 0.0f, WINDOW_WIDTH, ROW_HEIGHT));

		GUI.skin.label.fontSize = FONT_SIZE; // TODO scale this?
		GUI.skin.label.alignment = TextAnchor.MiddleCenter;
		GUI.skin.label.clipping = TextClipping.Overflow;

		string title = "";
		bool showPort = false;
		bool showReconnectButton = false;

		switch (connectionStatus) {
			case ConnectionStatus.Connecting:
				title = "Connecting...";
				break;
			case ConnectionStatus.LoggingIn:
				title = "Logging in...";
				break;
			case ConnectionStatus.Disconnected:
				int timeUntilReconnect = Mathf.CeilToInt(ArchipelagoBridge.instance.GetTimeUntilReconnect());
				title = $"Reconnecting in\n{(timeUntilReconnect)}";
				showPort = true;
				showReconnectButton = true;
				break;
			case ConnectionStatus.Connected:
				title = "Connected!";
				break;
			case ConnectionStatus.NoConnectionRequested:
			default:
				Assert.IsTrue(false, $"Invalid connection status {connectionStatus}");
				break;
		}

		GUI.Label(WINDOW_TEXT_RECT, title);

		if (showPort) {
			// TODO move ConnectionDialog positioning functions into a shared static class
			// or make these two classes have a common base class
			const string PORT_LABEL = "Port: ";
			float portLabelWidth = GUI.skin.label.CalcSize(new GUIContent(PORT_LABEL)).x;
			Rect portLabelRect = WINDOW_PORT_RECT with {
				width = portLabelWidth
			};
			GUI.Label(portLabelRect, PORT_LABEL);

			float portTextWidth = WINDOW_USABLE_SPACE - portLabelWidth;
			Rect portTextRect = WINDOW_PORT_RECT with {
				width = portTextWidth,
				x = portLabelWidth + WINDOW_HORIZONTAL_MARGIN
			};

			uint port = (uint)ArchipelagoBridge.instance.uri.Port;
			string portStr = GUI.TextField(portTextRect, port == 0 ? "" : port.ToString());
			if (portStr.Length == 0)
				port = 0;
			else if (uint.TryParse(portStr, out port) && port != ArchipelagoBridge.instance.uri.Port)
				ArchipelagoBridge.instance.uri = ArchipelagoBridge.instance.uri.CreateWithNewPort(port);
		}

		if (showReconnectButton) {
			if (GUI.Button(WINDOW_BUTTON_RECT, $"Reconnect Now")) {
				Main.Log.Log($"User forced reconnect");
				ArchipelagoBridge.instance.TryReconnect();
			}
		}
	}
}
