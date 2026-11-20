using BattleTech;
using HarmonyLib;
using UnityEngine;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class BulwarkAbilityDefPatches {
	private static readonly string detailsStr = "PASSIVE: COVER and GUARDED states both provide {0}% damage reduction rather than 20% damage " +
		"reduction. COVER and GUARDED together provide {1}% damage reduction.";
	public static string GetDetails() {
		float bulwarkDR = ArchipelagoBridge.instance.itemsHandler.GetBulwarkDamageReduction();
		if (bulwarkDR == 0.0f)
			bulwarkDR = Constants.BASE_BULWARK_DAMAGE_REDUCTION;
		float guardLevelTwoDR = Constants.COVER_OR_GUARDED_DAMAGE_REDUCTION + bulwarkDR;
		float guardLevelThreeDR = (Constants.COVER_OR_GUARDED_DAMAGE_REDUCTION * 2.0f) + bulwarkDR;

		int guardLevelTwoPercent = Mathf.RoundToInt(guardLevelTwoDR * 100.0f);
		int guardLevelThreePercent = Mathf.RoundToInt(guardLevelThreeDR * 100.0f);
		return string.Format(detailsStr, guardLevelTwoPercent, guardLevelThreePercent);
	}

	[HarmonyPatch(typeof(AbilityDef), nameof(AbilityDef.Description), MethodType.Getter)]
	[HarmonyPostfix]
	public static void GetDescription(AbilityDef __instance, ref BaseDescriptionDef __result) {
		// This gets called from the title screen while loading into a game, before APBridge is created
		ItemsHandler itemsHandler = ArchipelagoBridge.instance?.itemsHandler;
		if (itemsHandler == null)
			return;

		if (__result == null)
			return;

		if (__result.Id != null && CombatAbilityUtils.BTAbilityIDsToAPIDs.TryGetValue(__result.Id, out long apId) &&
				apId == ItemsHandler.BULWARK_ITEM_ID)
			__result.Details = GetDetails();
	}
}
