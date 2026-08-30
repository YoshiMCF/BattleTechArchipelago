using BattleTech;
using BattleTech.Framework;
using BattleTech.UI;
using HarmonyLib;
using System.Collections.Generic;
using UnityEngine.Events;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class LanceConfiguratorPanelPatches {
	[HarmonyPatch(typeof(LanceConfiguratorPanel), nameof(LanceConfiguratorPanel.SetData))]
	[HarmonyPrefix]
	public static void SetData(LanceConfiguratorPanel __instance, SimGameState sim, Contract contract, string playerGUID, List<MechDef> mechs,
			List<Pilot> pilots, bool allowUnevenLances, bool allowDuplicateMechs, int maxValue, int maxUnits, bool showStock,
			LanceConfiguration overrideLance, LanceConfiguration lastLance, string overrideLanceName,
			UnityAction confirmCB = null, UnityAction cancelCB = null) {

		LanceLoadoutUtils.instance.lanceHasLockedSlots = (overrideLance?.GetLanceUnits().Length ?? 0) > 0;
	}

	[HarmonyPatch(typeof(LanceConfiguratorPanel), nameof(LanceConfiguratorPanel.ValidateLanceTonnage))]
	[HarmonyPrefix]
	public static void ValidateLanceTonnage(LanceConfiguratorPanel __instance) {
		ContractOverride contract = __instance.activeContract?.Override;
		if (!LanceLoadoutUtils.instance.UseArchipelagoTonnageRestrictions(contract))
			return;

		int maxLanceTonnage = LanceLoadoutUtils.instance.maxLanceTonnage;
		if (maxLanceTonnage < Constants.MAX_POSSIBLE_LANCE_TONNAGE)
			__instance.lanceMaxTonnage = maxLanceTonnage;

		for (int i = 0; i < __instance.slotMaxTonnages.Length; ++i) {
			int slotMaxTonnage = LanceLoadoutUtils.instance.maxMechTonnageBySlot[i];
			if (slotMaxTonnage < Constants.MAX_POSSIBLE_MECH_TONNAGE)
				__instance.slotMaxTonnages[i] = slotMaxTonnage;
		}
	}
}
