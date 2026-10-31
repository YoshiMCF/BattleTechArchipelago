using BattleTech;
using BattleTech.UI;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class ShopDefItemPatches {
	[HarmonyPatch(typeof(ShopDefItem), nameof(ShopDefItem.GetShopDefSortVal))]
	[HarmonyPostfix]
	public static void GetShopDefSortVal(ShopDefItem __instance, ref int __result) {
		if (__instance.Type == ShopUtils.AP_SHOP_ITEM_TYPE)
			__result = 5;
	}
}
