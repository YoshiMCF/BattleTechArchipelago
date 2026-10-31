using Archipelago.MultiClient.Net.Models;
using BattleTech;
using BattleTech.UI;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.Events;

namespace BattleTechArchipelago;

public class InventoryDataObject_ShopAPLocation : InventoryDataObject_SHOP {

	public long id { get; private set; }

	public void Init(ShopDefItem itemDef, Shop shop, IMechLabDropTarget dropParent, UnityAction<InventoryItemElement> callback) {
		id = long.Parse(itemDef.ID);

		dataManager = UnityGameInstance.BattleTechGame.Simulation.DataManager;
		shopDefItem = itemDef;
		this.shop = shop;
		this.quantity = 1;
		this.dropTarget = dropParent;
		this.clickCallback = callback;
		ResetVisibilityTags();
		this.draggableItemType = ShopUtils.AP_SHOP_DRAGGABLE_ITEM_TYPE;

		if (ArchipelagoBridge.instance.AutoScoutShopLocations() && !ArchipelagoBridge.instance.scoutedLocations.ContainsKey(id)) {
			ArchipelagoBridge.instance.ScoutLocation(id);
			ArchipelagoBridge.instance.StartCoroutine(WaitForScoutLocation(this));
		}
	}

	public override void SetupLook(InventoryItemElement widget) {
		ItemWidget = widget; // TODO test this with a really long shop list

		widget.ItemType = ShopUtils.AP_SHOP_DRAGGABLE_ITEM_TYPE;
		widget.SetData(this, dropTarget, quantity, isStoreItem: true, clickCallback);
		foreach (GameObject go in widget.masterListOfElements)
			go.SetActive(false);
		foreach (GameObject go in widget.gearStoreElements)
			go.SetActive(true);
		RefreshInfoOnWidget(widget);
	}

	public void SetupLookForSelectedItemPanel(InventoryItemElement widget) {
		// Do not save off widget here.

		foreach (GameObject go in widget.masterListOfElements)
			go.SetActive(false);
		foreach (GameObject go in widget.gearSalvageElements)
			go.SetActive(true);
		RefreshInfoOnWidget(widget);

		// Do not kick off a coroutine to refresh loading text for when the location has been scouted.
		// ShopLocationPatches will handle that.
	}

	public override void CleanUp() { }

	public override int GetCBillValue() {
		return ArchipelagoBridge.instance.GetShopLocationCost();
	}

	public override string GetId() {
		return id.ToString(CultureInfo.InvariantCulture);
	}

	public override string GetName() {
		// TODO different name if disconnected
		if (ArchipelagoBridge.instance.AutoScoutShopLocations()) {
			if (ArchipelagoBridge.instance.scoutedLocations.TryGetValue(id, out SerializableItemInfo item))
				return item.ItemDisplayName;
			else
				return "Loading...";
		} else {
			return "Random Item";
		}
	}

	public override bool IsDuplicateContent(InventoryDataObject_BASE otherController) {
		return otherController.shopDefItem != null && otherController.shopDefItem.ID == shopDefItem.ID;
	}

	public override void RefreshInfo() {
		if (ItemWidget != null)
			RefreshInfoOnWidget(ItemWidget);
	}

	public override void RefreshInfoOnWidget(InventoryItemElement widget) {
		// TODO different name if disconnected
		if (ArchipelagoBridge.instance.AutoScoutShopLocations()) {
			if (ArchipelagoBridge.instance.scoutedLocations.TryGetValue(id, out SerializableItemInfo item)) {
				widget.itemName.SetText(item.ItemDisplayName);
				widget.manufacturerName.SetText(item.Player.Name);
			} else {
				widget.itemName.SetText($"Loading...");
				widget.manufacturerName.SetText("Archipelago");
			}
		} else {
			widget.itemName.SetText("Random Item");
			widget.manufacturerName.SetText("Archipelago");
		}

		RefreshPriceOnWidget(widget);
		widget.SetIconNotImageActive(true);
		widget.icon.vectorGraphics = dataManager.SVGCache.GetAsset(Main.AP_ICON_NAME);
		widget.gearBonusText.SetText("");
		widget.gearBonusTextB.SetText("");
		RefreshItemColor(widget);
		RefreshQuantity(widget);
	}

	public override void RefreshItemColor(InventoryItemElement widget) {
		for (int i = 0; i < widget.iconBGColors.Length; ++i) {
			UIColorRefTracker iconBGColor = widget.iconBGColors[i];
			if (i == 0) // icon background
				iconBGColor.SetUIColor(UIColor.Black);
			else
				iconBGColor.SetUIColor(UIColor.Gold);
		}
	}

	public void RefreshPriceOnWidget(InventoryItemElement widget) {
		// Use System instead of Faction for shop type here because it pulls from system.Def.FactionShopOwnerValue, which is not defined.
		int price = shop.GetPrice(shopDefItem, Shop.PurchaseType.Normal, Shop.ShopType.System);
		widget.SetSellTextColor(price <= UnityGameInstance.BattleTechGame.Simulation.Funds ? UIColor.White : UIColor.Red);
		widget.storeValueText.SetText(SimGameState.GetCBillString(price));
	}

	private static IEnumerator WaitForScoutLocation(InventoryDataObject_ShopAPLocation obj) {
		do {
			yield return null;
		} while (obj != null && !ArchipelagoBridge.instance.scoutedLocations.ContainsKey(obj.id));
		obj?.RefreshInfo();
	}
}
