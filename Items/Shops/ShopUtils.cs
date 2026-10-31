
using BattleTech;
using BattleTech.Data;
using System.Collections.Generic;
using UnityEngine.Assertions;

namespace BattleTechArchipelago;

public static class ShopUtils {
	// Map of StarSystemDef.CoreSystemID -> AP id
	// StarSystem.ID also works as a key
	// StarSystem.SystemID does NOT work - that can be something like starsystemdef_Weldry_Contested.
	public static readonly Dictionary<string, long> SHOP_STARSYSTEMS_AP_IDS_BY_BT_ID = new Dictionary<string, long> {
		{ "starsystemdef_Weldry", 1100 },
		{ "starsystemdef_Panzyr", 1200 },
		{ "starsystemdef_Smithon", 1300 },
		// Anvelt is part of Smithon
		// Can't go back to Artru
		{ "starsystemdef_Itrom", 1400 },
		{ "starsystemdef_Guldra", 1500 },
		{ "starsystemdef_Tyrlon", 1600 },
		// Lyris is part of Coromodir
		{ "starsystemdef_Coromodir", 1700 },
	};

	public const ShopItemType AP_SHOP_ITEM_TYPE = ShopItemType.None;
	public const ComponentType AP_SHOP_COMPONENT_TYPE = ComponentType.Special;
	public const MechLabDraggableItemType AP_SHOP_DRAGGABLE_ITEM_TYPE = MechLabDraggableItemType.NOT_SET;
	public const Shop.ShopType AP_SHOP_TYPE = Shop.ShopType.Faction;
	public const int AMMO_BOXES_PER_ITEM = 2;

	public static readonly long MIN_SHOP_LOCATION_ID;
	public static readonly long MAX_SHOP_LOCATION_ID;

	static ShopUtils() {
		MIN_SHOP_LOCATION_ID = long.MaxValue;
		MAX_SHOP_LOCATION_ID = long.MinValue;
		foreach (KeyValuePair<string, long> kvp in SHOP_STARSYSTEMS_AP_IDS_BY_BT_ID) {
			if (kvp.Value < MIN_SHOP_LOCATION_ID)
				MIN_SHOP_LOCATION_ID = kvp.Value;
			if (kvp.Value > MAX_SHOP_LOCATION_ID)
				MAX_SHOP_LOCATION_ID = kvp.Value;
		}
		MAX_SHOP_LOCATION_ID += Constants.DYNAMIC_IDS_PER_TYPE;
	}

	public static long? GetAPShopId(StarSystemDef def) {
		if (def == null)
			return null;
		if (SHOP_STARSYSTEMS_AP_IDS_BY_BT_ID.TryGetValue(def.CoreSystemID, out long result))
			return result;
		return null;
	}

	public static void AddItemsForSale(Shop shop) {
		List<ShopDefItem> items = new List<ShopDefItem>();
		foreach (long apId in ArchipelagoBridge.instance.itemsHandler.GetAllItemForSaleAPIds())
			foreach (ShopDefItem item in CreateRandomItems(apId))
				items.Add(item);

		shop.Sim.ItemCollectionResultGen.InsertShopDefItem(items, shop.ActiveInventory);
	}

	public static void AddItemsForSale(Shop shop, long apId) {
		List<ShopDefItem> items = new List<ShopDefItem>();
		foreach (ShopDefItem item in CreateRandomItems(apId))
			items.Add(item);

		shop.Sim.ItemCollectionResultGen.InsertShopDefItem(items, shop.ActiveInventory);
	}

	public static IEnumerable<ShopDefItem> CreateRandomItems(long apItemId) {
		if (!ShopUnlockableItemData.SHOP_UNLOCKS_BY_AP_ID.TryGetValue(apItemId, out ShopUnlockableItemData.BTIdsTypesAndCount btItems)) {
			Main.Log.LogError($"No item list for AP item id {apItemId}");
			yield break;
		}

		DataManager dm = UnityGameInstance.BattleTechGame.DataManager;

		for (int i = 0; i < btItems.count; ++i) {
			ShopUnlockableItemData.BTIdAndType btItem = btItems.btIdsAndTypes[UnityEngine.Random.Range(0, btItems.btIdsAndTypes.Length)];
			Main.Log.Log($"Created random item with BT id {btItem.id}, type {btItem.type} from AP id {apItemId}");

			if (btItem.type == ShopItemType.Weapon) {
				if (dm.WeaponDefs.TryGet(btItem.id, out WeaponDef weaponDef)) {
					string ammoBoxId = weaponDef.AmmoCategoryToAmmoBoxId;
					if (!string.IsNullOrEmpty(ammoBoxId) && weaponDef.StartingAmmoCapacity == 0) {
						Main.Log.Log($"  Created corresponding ammo {ammoBoxId} x{AMMO_BOXES_PER_ITEM}");
						yield return new ShopDefItem(ammoBoxId, ShopItemType.AmmunitionBox, DiscountModifier: 1.0f, Count: AMMO_BOXES_PER_ITEM,
							IsInfinite: false, IsDamaged: false, SellCost: 0);
					}
				} else
					throw new System.Exception($"Weapon id {btItem.id} is not loaded"); // Shop.GetItemDescription assumes everything is loaded
			}

			yield return new ShopDefItem(btItem.id, btItem.type, DiscountModifier: 1.0f, Count: 1, IsInfinite: false, IsDamaged: false, SellCost: 0);
		}
	}


}
