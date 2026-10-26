
using BattleTech;
using System.Collections.Generic;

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
}
