using BattleTech;
using HarmonyLib;
using UnityEngine;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class AbilityDefPatches {
	[HarmonyPatch(typeof(AbilityDef), nameof(AbilityDef.Description), MethodType.Getter)]
	[HarmonyPostfix]
	public static void GetDescription(AbilityDef __instance, ref BaseDescriptionDef __result) {
		// do NOT get __instance.Id here, it's implemented as __instance.Description.Id, which in this context is infinite recursion
		string btId = __result.Id;
		if (btId == null || !CombatAbilityUtils.BTAbilityIDsToAPIDs.TryGetValue(btId, out long apId))
			return;

		// This gets called from the title screen while loading into a game, before APBridge is created
		if (ArchipelagoBridge.instance?.itemsHandler == null)
			return;

		switch (apId) {
			case ItemsHandler.BULWARK_ITEM_ID:
				__result.Details = CombatAbilityUtils.GetBulwarkAPDetails();
				break;
			case ItemsHandler.SENSOR_LOCK_ITEM_ID:
				__result.Details = CombatAbilityUtils.GetSensorLockAPDetails();
				break;
			case ItemsHandler.COOLANT_VENT_ITEM_ID:
				__result.Details = CombatAbilityUtils.GetCoolantVentAbilityAPDetails();
				break;
		}
	}
}
