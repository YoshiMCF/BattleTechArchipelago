using Archipelago.MultiClient.Net.Models;
using BattleTech;
using BattleTech.Data;
using BattleTech.UI;
using HarmonyLib;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class SG_Shop_ScreenPatches {
	[HarmonyPatch(typeof(SG_Shop_Screen), nameof(SG_Shop_Screen.RefreshStoreTypeButtons))]
	[HarmonyPostfix]
	public static void RefreshStoreTypeButtons(SG_Shop_Screen __instance) {
		bool isArchipelagoSystem = ShopUtils.GetAPShopId(__instance.theSystem.Def).HasValue;
		if (isArchipelagoSystem) {
			LoadRequest loadRequest = __instance.dm.CreateLoadRequest();
			loadRequest.AddLoadRequest<Sprite>(BattleTechResourceType.Sprite, Main.AP_ICON_BW_NAME, delegate (string id, Sprite sprite) {
				__instance.FactionStoreButton.SetImageAndText(sprite, "ARCHIPELAGO");
			});
			loadRequest.ProcessRequests();
		}
	}

	[HarmonyPatch(typeof(SG_Shop_Screen), nameof(SG_Shop_Screen.AddShopItemToWidget))]
	[HarmonyPostfix]
	public static void AddShopItemToWidget(SG_Shop_Screen __instance, ShopDefItem itemDef, Shop shop, IMechLabDropTarget targetWidget,
			bool isSelling, bool isBulkAdd) {

		if (itemDef.Type == ShopUtils.AP_SHOP_ITEM_TYPE) {
			InventoryDataObject_ShopAPLocation invData = new InventoryDataObject_ShopAPLocation();
			invData.Init(itemDef, shop, targetWidget, new UnityAction<InventoryItemElement>(__instance.OnItemSelected));
			__instance.inventoryWidget.AddItemToInventory(invData, isBulkAdd);
			invData.SetItemDraggable(false);
		}
	}

	[HarmonyPatch(typeof(SG_Shop_Screen), nameof(SG_Shop_Screen.OnItemSelected))]
	[HarmonyPostfix]
	public static void OnItemSelected(SG_Shop_Screen __instance, InventoryItemElement item) {
		InventoryDataObject_ShopAPLocation apItem = item?.controller as InventoryDataObject_ShopAPLocation;
		if (apItem == null)
			return;

		__instance.GearDescriptionObject.SetActive(true);
		__instance.WeaponDescriptionObject.SetActive(false);
		__instance.MechPartDescriptionObject.SetActive(false);
		__instance.FullMechDescriptionObject.SetActive(false);

		//this.GearDetailPanel.FillInData(inventoryDataObject_SHOP.componentDef);
		// TODO different message if disconnected
		SG_Shop_GearDetailPanel gearPanel = __instance.GearDetailPanel;
		if (ArchipelagoBridge.instance.scoutedLocations.TryGetValue(apItem.id, out SerializableItemInfo scoutedItem)) {
			gearPanel.DescriptionText.SetText($"Awards {scoutedItem.ItemDisplayName} for {scoutedItem.Player.Name}.");
		} else if (ArchipelagoBridge.instance.AutoScoutShopLocations()) {
			gearPanel.DescriptionText.SetText($"Loading, please wait");
			__instance.StartCoroutine(WaitForScoutLocation(__instance, item));
			// No need to tell ArchipelagoBridge to scout for the location. InventoryDataObject_ShopAPLocation handles that.
		} else {
			gearPanel.DescriptionText.SetText($"Rewards are hidden until purchased.");
		}
		gearPanel.StartCoroutine(gearPanel.EndOfFrameScrollBarMovement());

		//this.selectedItemWidget.FillInGearDetail(inventoryDataObject_SHOP);
		SG_Shop_ItemSelectedPanel selectedPanel = __instance.selectedItemWidget;
		selectedPanel.WeaponSelectedObject.SetActive(false);
		selectedPanel.GearSelectedObject.SetActive(false);
		selectedPanel.MechSelectedObject.SetActive(false);
		selectedPanel.NothingSelectedObject.SetActive(false);
		//new InventoryDataObject_SalvageGear().InitAndFillInSpecificWidget(...)
		apItem.SetupLookForSelectedItemPanel(selectedPanel.SelectedItemWidget);
		selectedPanel.SelectedItemWidgetObject.SetActive(true);
	}

	[HarmonyPatch(typeof(SG_Shop_Screen), nameof(SG_Shop_Screen.CheckMechPartCannotPruchaseInMechLab))]
	[HarmonyPostfix]
	public static void CheckMechPartCannotPruchaseInMechLab(SG_Shop_Screen __instance, ref bool __result) {
		if (__instance.simState.InMechLabStore() && __instance.selectedController?.GetItemType() == ShopUtils.AP_SHOP_DRAGGABLE_ITEM_TYPE) {
			__instance.WarningText.SetText("Archipelago items cannot be purchased while in the Mech Lab");
			__instance.WarningAreaObject.SetActive(true);
			__result = true;
		}
	}

	public static IEnumerator WaitForScoutLocation(SG_Shop_Screen self, InventoryItemElement item) {
		InventoryDataObject_ShopAPLocation apItem = (InventoryDataObject_ShopAPLocation)item.controller;
		SerializableItemInfo scoutedItem = null;
		do {
			yield return null;
		} while (!ArchipelagoBridge.instance.scoutedLocations.TryGetValue(apItem.id, out scoutedItem) && self.selectedController == apItem);

		if (self.selectedController == apItem)
			self.OnItemSelected(item);
	}
}
