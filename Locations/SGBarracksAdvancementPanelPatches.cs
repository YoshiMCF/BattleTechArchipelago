using BattleTech;
using BattleTech.UI;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class SGBarracksAdvancementPanelPatches {
	[HarmonyPatch(typeof(SGBarracksAdvancementPanel), nameof(SGBarracksAdvancementPanel.SetPilot))]
	[HarmonyPostfix]
	public static void SetPilot(SGBarracksAdvancementPanel __instance, Pilot p, bool setBasePilot) {
		ArchipelagoBridge.instance.locationsHandler.DoChecks();
	}
}
