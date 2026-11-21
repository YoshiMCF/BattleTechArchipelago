using BattleTech;
using BattleTech.Data;
using BattleTech.UI;
using HarmonyLib;
using UnityEngine.Assertions;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class LanceLoadoutSlotTonnagePatches {
	[HarmonyPatch(typeof(LanceLoadoutSlot), nameof(LanceLoadoutSlot.SetData))]
	[HarmonyPrefix]
	public static void SetData(LanceLoadoutSlot __instance, LanceConfiguratorPanel LC, SimGameState sim, DataManager dataManager,
			bool useDragAndDrop, bool locked, float minTonnage, ref float maxTonnage) {

		// bool locked is not used by the game. Instead, the game always calls this function with locked=false,
		// then later calls each LanceLoadoutSlot.SetLockedData().
		// See LanceLoadoutUtils.lanceHasLockedSlots.
		if (!LanceLoadoutTonnageUtils.instance.UseArchipelagoTonnageRestrictions(LC.activeContract?.Override))
			return;

		int mySlotIndex = -1;
		for (int i = 0; i < LC.loadoutSlots.Length; ++i) {
			if (LC.loadoutSlots[i] == __instance) {
				mySlotIndex = i;
				break;
			}
		}
		Assert.IsTrue(mySlotIndex != -1);

		int apTonnage = ArchipelagoBridge.instance.itemsHandler.GetMechSlotTonnage(mySlotIndex);
		if (apTonnage < Constants.MAX_MECH_TONNAGE)
			maxTonnage = apTonnage;
	}
}
