using BattleTech;
using HarmonyLib;
using System.Collections.Generic;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class MechStatisticsRulesAbilityPatches {
	[HarmonyPatch(typeof(MechStatisticsRules), nameof(MechStatisticsRules.GetInitiativeModifierFromEffectData))]
	[HarmonyPostfix]
	public static void GetInitiativeModifierFromEffectData(EffectData effect, bool checkForLanceWideEffect,
		Dictionary<string, int> effectStackCounter, ref int __result) {

		// This function is only called from LanceLoadoutSlot and LanceConfiguratorPanel so we don't have to worry about team

		if (checkForLanceWideEffect || effect?.Description?.Id != "AbilityDefT8A")
			return;

		if (!ArchipelagoBridge.instance.itemsHandler.HasItem(ItemsHandler.MASTER_TACTICIAN_ITEM_ID))
			__result = 0;
	}
}
