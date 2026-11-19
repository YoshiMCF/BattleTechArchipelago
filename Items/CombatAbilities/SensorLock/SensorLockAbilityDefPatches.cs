using BattleTech;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class SensorLockAbilityDefPatches {
	[HarmonyPatch(typeof(AbilityDef), nameof(AbilityDef.Description), MethodType.Getter)]
	[HarmonyPostfix]
	public static void GetDescription(AbilityDef __instance, ref BaseDescriptionDef __result) {
		// do NOT get __instance.Id here, it's implemented as __instance.Description.Id, which in this context is infinite recursion
		string btId = __result.Id;

		if (btId == null || !CombatAbilityUtils.BTAbilityIDsToAPIDs.TryGetValue(btId, out long APId) || APId != ItemsHandler.SENSOR_LOCK_ITEM_ID)
			return;

		// This gets called from the title screen while loading into a game, before APBridge is created
		ItemsHandler itemsHandler = ArchipelagoBridge.instance?.itemsHandler;
		if (itemsHandler == null)
			return;

		int pipsStripped = itemsHandler.GetSensorLockPipsStripped();
		int impairedStacks = itemsHandler.GetSensorLockImpairedStacks();

		__result.Details = $"ACTION: Select a target within sensor range to reveal it until the end of the current round and remove " +
			$"{pipsStripped} of its EVASIVE charges. The target also gains +{impairedStacks} SENSORS IMPAIRED effect.";
	}
}
