using BattleTech;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class SimGameStateShopPatches {
	[HarmonyPatch(typeof(SimGameState), nameof(SimGameState.AddFromShopDefItem))]
	[HarmonyPrefix]
	public static bool AddFromShopDefItem(SimGameState __instance, ShopDefItem item, bool useCount, int cost, SimGamePurchaseMessage.TransactionType transactionType) {
		if (item.Type != ShopUtils.AP_SHOP_ITEM_TYPE)
			return true;

		ArchipelagoBridge.instance.locationsHandler.CompleteShopLocationCheck(long.Parse(item.ID));
		return false; // default implementation will throw given ShopItemType.None
	}
}
