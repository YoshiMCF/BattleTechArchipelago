
using BattleTech;
using HarmonyLib;

namespace BattleTechArchipelago.Locations;

[HarmonyPatch]
public static class SimGameStateLocationPatches {
	[HarmonyPatch(typeof(SimGameState), nameof(SimGameState.AddArgoUpgrade))]
	[HarmonyPrefix]
	public static bool AddArgoUpgrade(SimGameState __instance, ShipModuleUpgrade upgrade) {
		// These two are used by the tech tree and monthly upkeep systems
		__instance.shipUpgrades.Add(upgrade);
		__instance.purchasedArgoUpgrades.Add(upgrade.Description.Id);

		if (__instance.CurDropship == DropshipType.Argo) {
			/* Used by events. Archipelago inserts these via items.
			if (upgrade.Tags != null && !upgrade.Tags.IsEmpty) {
				__instance.companyTags.AddRange(upgrade.Tags);
			}
			*/
			/* Archipelago inserts these via items
			foreach (SimGameStat simGameStat in upgrade.Stats) {
				__instance.SetCompanyStat(simGameStat);
			}
			*/
			// Sets the visual state of the ship
			if (upgrade.Actions != null) {
				SimGameResultAction[] actions = upgrade.Actions;
				for (int i = 0; i < actions.Length; i++) {
					SimGameState.ApplyEventAction(actions[i], null);
				}
			}
		}
		__instance.RoomManager.RefreshTimeline(false);

		Main.Log.LogDebug($"Add Argo Upgrade {upgrade.Description.Id}, starting checks");
		ArchipelagoBridge.instance.locationsHandler.DoChecks();
		return false;
	}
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
