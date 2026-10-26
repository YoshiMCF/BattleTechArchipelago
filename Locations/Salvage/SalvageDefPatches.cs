using BattleTech;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class SalvageDefPatches {
	[HarmonyPatch(typeof(SalvageDef), nameof(SalvageDef.GetSalvageSortVal))]
	[HarmonyPostfix]
	public static void GetSalvageSortVal(SalvageDef __instance, ref int __result) {
		if (__instance.ComponentType == SalvageUtils.AP_SALVAGE_COMPONENT_TYPE)
			__result = 5; 
	}
}
