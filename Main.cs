using BattleTech;
using BattleTech.Data;
using HarmonyLib;
using HBS.Logging;
using SVGImporter;
using System.IO;
using UnityEngine;
using UnityEngine.Assertions;
using Logger = HBS.Logging.Logger;

namespace BattleTechArchipelago;

public static class Main {
	// Thanks to Torvosaure on the AP Discord
	public static readonly string AP_ICON_NAME = "ap_logo";
	public static readonly string AP_ICON_BW_NAME = "ap_logo_bw";

	// TODO change to LogLevel.Log in release for 1.0.0
	public static readonly ILog Log = Logger.GetLogger(nameof(BattleTechArchipelago), LogLevel.Debug);
	public static void Start() {
		Log.Log("Starting");

		PatchAll();

		Log.Log("Started");
	}

	private static void PatchAll() {
		Log.Log("Patching");

		// apply all patches that are in classes annotated with [HarmonyPatch]
		Harmony.CreateAndPatchAll(typeof(Main).Assembly);

		// run a specific patch found in a class which wasn't annotated with HarmonyPatch and therefore wasn't applied earlier
		Harmony.CreateAndPatchAll(typeof(Main));

#if DEBUG
		// Debug hack to verify large lists of ids
		Harmony.CreateAndPatchAll(typeof(ShopUnlockableItemData));
#endif
	}

	public static void LoadAPIcons() {
		Log.Log("Loading AP icons");

		LoadRequest loadRequest = UnityGameInstance.BattleTechGame.DataManager.CreateLoadRequest();
		loadRequest.AddLoadRequest<SVGAsset>(BattleTechResourceType.SVGAsset, AP_ICON_NAME, callback: null);
		loadRequest.ProcessRequests();
	}

	public static void LogStack(LogLevel logLevel = LogLevel.Debug) {
		Log.LogAtLevel(logLevel, new System.Diagnostics.StackTrace(skipFrames: 1));
	}

	[HarmonyPatch(typeof(VersionInfo), nameof(VersionInfo.GetReleaseVersion))]
	[HarmonyPostfix]
	[HarmonyAfter("io.github.mpstark.ModTek")]
	static void GetReleaseVersion(ref string __result) {
		var old = __result;
		__result = old + "\nBTArchipelago v0.0.1";
	}
}
