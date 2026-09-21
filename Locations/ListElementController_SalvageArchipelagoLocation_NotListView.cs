using Archipelago.MultiClient.Net.Models;
using BattleTech;
using BattleTech.UI;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace BattleTechArchipelago;

public class ListElementController_SalvageArchipelagoLocation_NotListView : ListElementController_BASE_NotListView {

	public long id { get; private set; }

	private bool _isConfirmed;

	public void InitAndCreate(SalvageDef salvageDef, IMechLabDropTarget dropParent, bool isConfirmed = false) {
		this.salvageDef = salvageDef;// A salvage def is required for sorting and to make AAR_SalvageScreen.SalvageConfirmed() not throw this item out
		id = long.Parse(salvageDef.RewardID);
		_isConfirmed = isConfirmed;
		InitAndCreate(UnityGameInstance.BattleTechGame.Simulation.DataManager);

		ItemWidget.SetData(this, dropParent, quantity: 1);
		SetupLook(ItemWidget);

		if ((ArchipelagoBridge.instance.AutoScoutSalvageLocations() || _isConfirmed) && !ArchipelagoBridge.instance.scoutedLocations.ContainsKey(id)) {
			ArchipelagoBridge.instance.ScoutLocation(id);
			// ItemWidget either becomes inactive or otherwise stops all coroutines next frame
			// Run this on something guaranteed to stay active.
			ArchipelagoBridge.instance.StartCoroutine(WaitForScoutLocation(this));
		}
	}

	public override void SetupLook(InventoryItemElement_NotListView widget) {
		widget.ItemType = MechLabDraggableItemType.NOT_SET;
		foreach (GameObject go in widget.masterListOfElements)
			go.SetActive(false);
		foreach (GameObject go in widget.gearSalvageElements)
			go.SetActive(true);
		RefreshInfoOnWidget(widget);
	}

	public override void RefreshInfo() => RefreshInfoOnWidget(ItemWidget);

	public override void RefreshInfoOnWidget(InventoryItemElement_NotListView widget) {
		if (ArchipelagoBridge.instance.AutoScoutSalvageLocations() || _isConfirmed) {
			if (ArchipelagoBridge.instance.scoutedLocations.TryGetValue(id, out ScoutedItemInfo item)) {
				widget.itemName.SetText(item.ItemDisplayName);
				widget.manufacturerName.SetText(item.Player.Name);
			} else {
				// TODO different message if disconnected
				widget.itemName.SetText("Loading...");
				widget.manufacturerName.SetText("Archipelago");
			}
		} else {
			widget.itemName.SetText("Random Item");
			widget.manufacturerName.SetText("Archipelago");
		}

		widget.SetIconNotImageActive(true);
		SVGImporter.SVGAsset svg = dataManager.SVGCache.GetAsset(Main.AP_ICON_NAME);
		widget.icon.vectorGraphics = svg;
		RefreshItemColor(widget);
		RefreshQuantity(widget);
	}

	public override void CleanUp() { }

	public override int GetCBillValue() {
		return 0;
	}

	// Tiebreaker to use when sorting, after salvageDef.ComponentType
	// See MechLabInventoryWidget.SortBy_SalvageTypeThenName() -> SortBy_Name
	public override string GetName() {
		if (ArchipelagoBridge.instance.scoutedLocations.TryGetValue(id, out ScoutedItemInfo item))
			return item.ItemDisplayName;
		return "";
	}

	// Second tiebreaker to use when sorting
	// See MechLabInventoryWidget.SortBy_SalvageTypeThenName() -> SortBy_Name
	public override string GetId() {
		return id.ToString(CultureInfo.InvariantCulture);
	}

	public override bool IsDuplicateContent(ListElementController_BASE_NotListView otherController) {
		return otherController.salvageDef != null &&
			otherController.salvageDef.RewardID == salvageDef.RewardID &&
			ItemWidget.ItemType == otherController.ItemWidget.ItemType;
	}

	public override void RefreshItemColor(InventoryItemElement_NotListView widget) {
		for (int i = 0; i < widget.iconBGColors.Length; ++i) {
			UIColorRefTracker iconBGColor = widget.iconBGColors[i];
			if (i == 0) // icon background
				iconBGColor.SetUIColor(UIColor.Black);
			else
				iconBGColor.SetUIColor(UIColor.Gold);
		}
	}

	public override void RefreshQuantity(InventoryItemElement_NotListView widget) {
		widget.qtyElement.SetActive(false);
	}

	private static IEnumerator WaitForScoutLocation(ListElementController_SalvageArchipelagoLocation_NotListView controller) {
		do {
			yield return null;
		} while (controller != null && !ArchipelagoBridge.instance.scoutedLocations.ContainsKey(controller.id));
		controller?.RefreshInfo();
	}
}
