using BattleTech;
using HarmonyLib;
using System.Collections.Generic;
using System.Globalization;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class StarSystemPatches {
	[HarmonyPatch(typeof(StarSystem), nameof(StarSystem.HasFactionStore))]
	[HarmonyPostfix]
	public static void HasFactionStore(StarSystem __instance, ref bool __result) {
		__result |= ShopUtils.GetAPShopId(__instance.Def).HasValue;
	}

	[HarmonyPatch(typeof(StarSystem), nameof(StarSystem.CanUseFactionStore))]
	[HarmonyPostfix]
	public static void CanUseFactionStore(StarSystem __instance, ref bool __result) {
		__result |= ShopUtils.GetAPShopId(__instance.Def).HasValue;
	}
}
