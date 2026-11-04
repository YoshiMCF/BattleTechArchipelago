using Archipelago.MultiClient.Net.Models;
using BattleTech;
using BattleTech.UI;
using HarmonyLib;
using System.Collections.Generic;
using System.Text;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class CombatHUDMechwarriorTrayPatches {

	[HarmonyPatch(typeof(CombatHUDMechwarriorTray), nameof(CombatHUDMechwarriorTray.ResetMechwarriorButtons))]
	[HarmonyPostfix]
	public static void ResetMechwarriorButtons(CombatHUDMechwarriorTray __instance, AbstractActor actor) {
		if (!ArchipelagoBridge.instance.itemsHandler.HasItem(ItemsHandler.PRECISION_SHOT_ITEM_ID))
			__instance.MoraleButtons[0].DisableButton();
		if (!ArchipelagoBridge.instance.itemsHandler.HasItem(ItemsHandler.VIGILANCE_ITEM_ID))
			__instance.MoraleButtons[1].DisableButton();
	}
}
