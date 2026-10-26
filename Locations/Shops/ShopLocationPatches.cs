using BattleTech;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class ShopLocationPatches {
	[HarmonyPatch(typeof(Shop), nameof(Shop.GetItemDescription))]
	[HarmonyPrefix]
	public static bool GetItemDescription(Shop __instance, ShopDefItem item, ref DescriptionDef __result) {
		if (item.Type == ShopUtils.AP_SHOP_ITEM_TYPE) {
			__result = new DescriptionDef(Id: item.ID, Name: "Name", Details: "Details", Icon: Main.AP_ICON_NAME,
					ArchipelagoBridge.instance.GetShopLocationCost(), Rarity: 0.0f, Purchasable: true, Manufacturer: "Archipelago", Model: "Model",
					UIName: item.ID);
			return false;
		}
		return true;
	}

	[HarmonyPatch(typeof(Shop), nameof(Shop.ShopItemTypeToComponentType))]
	[HarmonyPrefix]
	public static bool ShopItemTypeToComponentType(ShopItemType type, ref ComponentType __result) {
		if (type == ShopUtils.AP_SHOP_ITEM_TYPE) {
			__result = ShopUtils.AP_SHOP_COMPONENT_TYPE;
			return false;
		}
		return true;
	}

	[HarmonyPatch(typeof(Shop), nameof(Shop.ComponentTypeToStopItemType))]
	[HarmonyPrefix]
	public static bool ComponentTypeToShopItemType(ComponentType type, ref ShopItemType __result) {
		if (type == ShopUtils.AP_SHOP_COMPONENT_TYPE) {
			__result = ShopUtils.AP_SHOP_ITEM_TYPE;
			return false;
		}
		return true;
	}

	[HarmonyPatch(typeof(Shop), nameof(Shop.GetPrice))]
	[HarmonyPostfix]
	public static void GetPrice(Shop __instance, ShopDefItem item, Shop.PurchaseType purchaseType, Shop.ShopType shopType, ref int __result) {
		if (shopType == ShopUtils.AP_SHOP_TYPE && ShopUtils.GetAPShopId(__instance.system.Def).HasValue)
			// Use Normal instead of Special for purchase type because item.DiscountModifier is 0
			// Use System instead of Faction for shop type here because Faction pulls from system.Def.FactionShopOwnerValue, which is not defined.
			__result = __instance.GetPrice(item, Shop.PurchaseType.Normal, Shop.ShopType.System);
	}
}
