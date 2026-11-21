using BattleTech;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class BulwarkEffectDataPatches {
	// Can't patch Description because Description is a field instead of a property

	[HarmonyPatch(typeof(EffectData), nameof(EffectData.CreateCopy))]
	[HarmonyPostfix]
	public static void CreateCopy(EffectData original, ref EffectData __result) {
		ItemsHandler itemsHandler = ArchipelagoBridge.instance.itemsHandler;
		if (itemsHandler == null)
			return;

		if (__result.Description.Id != null && CombatAbilityUtils.BTAbilityIDsToAPIDs.TryGetValue(__result.Description.Id, out long apId) &&
				apId == ItemsHandler.BULWARK_ITEM_ID)
			__result.Description.Details = CombatAbilityUtils.GetBulwarkAPDetails();
	}

	[HarmonyPatch(typeof(EffectData), nameof(EffectData.LoadComplete))]
	[HarmonyPostfix]
	public static void LoadComplete(EffectData __instance) {
		ItemsHandler itemsHandler = ArchipelagoBridge.instance.itemsHandler;
		if (itemsHandler == null)
			return;

		if (__instance.Description.Id != null && CombatAbilityUtils.BTAbilityIDsToAPIDs.TryGetValue(__instance.Description.Id, out long apId) &&
				apId == ItemsHandler.BULWARK_ITEM_ID)
			__instance.Description.Details = CombatAbilityUtils.GetBulwarkAPDetails();
	}
}
