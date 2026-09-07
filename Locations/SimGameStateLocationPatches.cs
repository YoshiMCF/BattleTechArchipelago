
using BattleTech;
using HarmonyLib;

namespace BattleTechArchipelago.Locations;

[HarmonyPatch]
public static class SimGameStateLocationPatches {
	/*
	[HarmonyPatch(typeof(SimGameState), nameof(SimGameState.ApplyEventAction))]
	[HarmonyPostfix]
	public static void ApplyEventAction(SimGameResultAction action, object additionalObject) {
		Main.Log.LogDebug($"Event action {action} ({additionalObject}) applied, starting checks");
		ArchipelagoBridge.instance.locationsHandler.DoChecks();
	}

	[HarmonyPatch(typeof(SimGameState), nameof(SimGameState.UpdateMilestones))]
	[HarmonyPostfix]
	public static void UpdateMilestones() {
		Main.Log.LogDebug($"Update milestones called, starting checks");
		ArchipelagoBridge.instance.locationsHandler.DoChecks();
	}
	*/
}
