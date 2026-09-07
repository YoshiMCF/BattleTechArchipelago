
using BattleTech;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class GameInstancePatches {
	[HarmonyPatch(typeof(GameInstance), nameof(GameInstance.CreateSim))]
	[HarmonyPostfix]
	public static void CreateSim(SimGameState.SimGameType gameType, bool debug = false) {
		ArchipelagoBridge.instance.locationsHandler.AddMilestoneListener();
	}
}
