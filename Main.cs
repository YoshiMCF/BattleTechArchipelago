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
	}

	public static void LoadAPLogo() {
		string dir = Path.GetDirectoryName(typeof(Main).Assembly.Location);
		string logoPath = Path.Combine(dir, "ap_logo.svg");

		Log.Log($"Loading AP logo {logoPath}");

		LoadRequest loadRequest = UnityGameInstance.BattleTechGame.DataManager.CreateLoadRequest();
		loadRequest.AddLoadRequest<SVGAsset>(BattleTechResourceType.SVGAsset, AP_ICON_NAME, callback: null);
		loadRequest.ProcessRequests();
	}

	[HarmonyPatch(typeof(VersionInfo), nameof(VersionInfo.GetReleaseVersion))]
	[HarmonyPostfix]
	[HarmonyAfter("io.github.mpstark.ModTek")]
	static void GetReleaseVersion(ref string __result) {
		var old = __result;
		__result = old + "\nBTArchipelago v0.0.1";
	}
}
