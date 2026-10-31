using BattleTech;
using HarmonyLib;
using System.Collections.Generic;
using System.Globalization;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class ShopItemPatches {
	[HarmonyPatch(typeof(Shop), nameof(Shop.Initialize))]
	[HarmonyPostfix]
	public static void Initialize(Shop __instance, List<string> collections, Shop.ShopType shopType, Shop.RefreshType refreshShop) {
		// Default implementation skips setting ThisShopType and requestedShopUpdate when collections is null or empty.
		// AP shops can be empty.
		if (shopType == ShopUtils.AP_SHOP_TYPE && ShopUtils.GetAPShopId(__instance.system?.Def).HasValue) {
			__instance.ThisShopType = shopType;

			// If collections.Count > 0, it'll generate items and then conditionally refresh the shop.
			if (collections == null || collections.Count == 0) {
				switch (refreshShop) {
					case Shop.RefreshType.None:
						break;
					case Shop.RefreshType.RefreshIfEmpty:
						if (__instance.ActiveInventory.Count == 0) {
							__instance.requestedShopUpdate = Shop.RefreshType.None;
							__instance.RefreshShop();
						}
						// Original code doesn't set requestedShopUpdate to None if there's anything in ActiveInventory. Probably a bug.
						break;
					case Shop.RefreshType.ForceRefresh:
						__instance.requestedShopUpdate = Shop.RefreshType.None;
						__instance.RefreshShop();
						break;
				}
			}
		}
	}

	[HarmonyPatch(typeof(Shop), nameof(Shop.RefreshShop))]
	[HarmonyPostfix]
	public static void RefreshShop(Shop __instance) {
		if (__instance.ThisShopType != ShopUtils.AP_SHOP_TYPE)
			return;
		long? shopAPId = ShopUtils.GetAPShopId(__instance.system?.Def);
		if (!shopAPId.HasValue)
			return;

		if (ArchipelagoBridge.instance == null) {
			// Still loading, can't access Archipelago yet.
			return;
		}

		__instance.AddPurchasableLocations(shopAPId.Value);
		ShopUtils.AddItemsForSale(__instance);
	}

	public static void AddPurchasableLocations(this Shop self, long shopAPId) {
		List<long> locationIds = ArchipelagoBridge.instance.locationsHandler.GetUnclaimedShopLocations(shopAPId);
		List<ShopDefItem> items = new List<ShopDefItem>(locationIds.Count);
		foreach (long itemAPId in locationIds) {
			string idStr = itemAPId.ToString(CultureInfo.InvariantCulture);
			items.Add(new ShopDefItem(idStr, ShopUtils.AP_SHOP_ITEM_TYPE, 0.0f, 1, IsInfinite: false, IsDamaged: false,
				ArchipelagoBridge.instance.GetShopLocationCost()));

			Main.Log.LogDebug($"RefreshShop: created item with AP id {itemAPId}");
		}
		// See Shop.OnItemsCollected. InsertShopDefItem handles combining quantities, including infinite items.
		// No need to check for duplicates, the initial implementation starts with a call to Clear().
		self.Sim.ItemCollectionResultGen.InsertShopDefItem(items, self.ActiveInventory);
	}
}
