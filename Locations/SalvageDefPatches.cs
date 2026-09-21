using BattleTech;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class SalvageDefPatches {
	[HarmonyPatch(typeof(SalvageDef), nameof(SalvageDef.GetSalvageSortVal))]
	[HarmonyPostfix]
	public static void GetSalvageSortVal(SalvageDef __instance, ref int __result) {
		if (__instance.ComponentType == ComponentType.Special)
			__result = 5; 
	}
}
