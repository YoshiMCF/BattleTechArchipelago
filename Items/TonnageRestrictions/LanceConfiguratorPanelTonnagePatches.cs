using BattleTech;
using BattleTech.Framework;
using BattleTech.UI;
using HarmonyLib;
using System.Collections.Generic;
using UnityEngine.Events;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class LanceConfiguratorPanelTonnagePatches {
	[HarmonyPatch(typeof(LanceConfiguratorPanel), nameof(LanceConfiguratorPanel.SetData))]
	[HarmonyPrefix]
	public static void SetData(LanceConfiguratorPanel __instance, SimGameState sim, Contract contract, string playerGUID, List<MechDef> mechs,
			List<Pilot> pilots, bool allowUnevenLances, bool allowDuplicateMechs, int maxValue, int maxUnits, bool showStock,
			LanceConfiguration overrideLance, LanceConfiguration lastLance, string overrideLanceName,
			UnityAction confirmCB = null, UnityAction cancelCB = null) {

		LanceLoadoutTonnageUtils.instance.lanceHasLockedSlots = (overrideLance?.GetLanceUnits().Length ?? 0) > 0;
	}

	[HarmonyPatch(typeof(LanceConfiguratorPanel), nameof(LanceConfiguratorPanel.ValidateLanceTonnage))]
	[HarmonyPrefix]
	public static void ValidateLanceTonnage(LanceConfiguratorPanel __instance) {
		ContractOverride contract = __instance.activeContract?.Override;
		if (!LanceLoadoutTonnageUtils.instance.UseArchipelagoTonnageRestrictions(contract))
			return;

		int maxLanceTonnage = ArchipelagoBridge.instance.itemsHandler.GetLanceTonnage();
		if (maxLanceTonnage < Constants.MAX_LANCE_TONNAGE)
			__instance.lanceMaxTonnage = maxLanceTonnage;

		for (int i = 0; i < __instance.slotMaxTonnages.Length; ++i) {
			int slotMaxTonnage = ArchipelagoBridge.instance.itemsHandler.GetMechSlotTonnage(i);
			if (slotMaxTonnage < Constants.MAX_MECH_TONNAGE)
				__instance.slotMaxTonnages[i] = slotMaxTonnage;
		}
	}
}
