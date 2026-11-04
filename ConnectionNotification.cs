using BattleTech;
using UnityEngine;

namespace BattleTechArchipelago;

public enum ConnectionStatus {
	NoConnectionRequested, // e.g. main menu
	Connecting,
	LoggingIn,
	Connected,
	Disconnected
}

public class ConnectionNotification : MonoBehaviour {

	// TODO MCF HERE set this from APBridge
	public ConnectionStatus connectionStatus = ConnectionStatus.LoggingIn;

	private static readonly int WINDOW_ID = nameof(ConnectionNotification).GetHashCode();
	private const int FONT_SIZE = 20;
	private const float ROW_HEIGHT = FONT_SIZE * 1.5f;
	private const float WINDOW_WIDTH = 200.0f;
	private const float WINDOW_HORIZONTAL_MARGIN = 20.0f;
	private const float WINDOW_USABLE_SPACE = WINDOW_WIDTH - WINDOW_HORIZONTAL_MARGIN * 2.0f;
	private static readonly Rect WINDOW_TEXT_RECT = new Rect(WINDOW_HORIZONTAL_MARGIN, ROW_HEIGHT, WINDOW_USABLE_SPACE, ROW_HEIGHT * 2.0f);
	private static readonly Rect WINDOW_BUTTON_RECT = new Rect(WINDOW_HORIZONTAL_MARGIN, ROW_HEIGHT * 3.0f, WINDOW_USABLE_SPACE, ROW_HEIGHT);
	private const float FADE_DURATION = 3.0f;

	private Rect _windowRect;
	private float _alpha;
	private GUIStyle _labelStyle = new GUIStyle();

	void Awake() {
		// Use Camera.main.pixelHeight|Width instead of Screen?
		float windowWidth = WINDOW_WIDTH;
		float windowHeight = ROW_HEIGHT * 4.5f;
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

		switch (connectionStatus) {
			case ConnectionStatus.Connecting:
				GUI.Label(WINDOW_TEXT_RECT, "Connecting...");
				break;
			case ConnectionStatus.LoggingIn:
				GUI.Label(WINDOW_TEXT_RECT, "Logging in...");
				break;
			case ConnectionStatus.Disconnected:
				float timeUntilReconnect = ArchipelagoBridge.instance.GetTimeUntilReconnect();
				GUI.Label(WINDOW_TEXT_RECT, $"Reconnecting in\n{Mathf.CeilToInt(timeUntilReconnect)}");
				if (GUI.Button(WINDOW_BUTTON_RECT, $"Reconnect Now")) {
					Main.Log.Log($"User forced reconnect");
					ArchipelagoBridge.instance.TryReconnect();
				}
				break;
			case ConnectionStatus.Connected:
				GUI.Label(WINDOW_TEXT_RECT, "Connected!");
				break;
			case ConnectionStatus.NoConnectionRequested:
			default:
				throw new System.Exception($"Invalid connection status {connectionStatus}");
		}
	}
}
