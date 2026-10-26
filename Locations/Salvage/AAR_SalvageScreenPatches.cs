using BattleTech;
using BattleTech.UI;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class AAR_SalvageScreenPatches {
	[HarmonyPatch(typeof(AAR_SalvageScreen), nameof(AAR_SalvageScreen.AddNewSalvageEntryToWidget))]
	[HarmonyPostfix]
	public static void AddNewSalvageEntryToWidget(AAR_SalvageScreen __instance, SalvageDef salvageDef, IMechLabDropTarget targetWidget) {
		if (salvageDef.ComponentType != SalvageUtils.AP_SALVAGE_COMPONENT_TYPE)
			return;

		ListElementController_SalvageArchipelagoLocation_NotListView controller = new ListElementController_SalvageArchipelagoLocation_NotListView();
		controller.InitAndCreate(salvageDef, targetWidget);
		targetWidget.OnAddItem(controller.ItemWidget, validate: false);
		__instance.AllSalvageControllers.Add(controller);
	}

	[HarmonyPatch(typeof(AAR_SalvageScreen), nameof(AAR_SalvageScreen.GetNewSalvageUnitFromStackForDrag))]
	[HarmonyPostfix]
	public static void GetNewSalvageUnitFromStackForDrag(AAR_SalvageScreen __instance, SalvageDef salvageDef, ref InventoryItemElement_NotListView __result) {
		if (salvageDef.ComponentType != SalvageUtils.AP_SALVAGE_COMPONENT_TYPE)
			return;

		ListElementController_SalvageArchipelagoLocation_NotListView controller = new ListElementController_SalvageArchipelagoLocation_NotListView();
		controller.InitAndCreate(salvageDef, null);
		__instance.AllSalvageControllers.Add(controller);
		__result = controller.ItemWidget;
	}

	[HarmonyPatch(typeof(AAR_SalvageScreen), nameof(AAR_SalvageScreen.AddNewSalvageLeftover))]
	[HarmonyPostfix]
	public static void AddNewSalvageLeftover(AAR_SalvageScreen __instance, SalvageDef salvageDef) {
		if (salvageDef.ComponentType != SalvageUtils.AP_SALVAGE_COMPONENT_TYPE)
			return;

		ListElementController_SalvageArchipelagoLocation_NotListView controller = new ListElementController_SalvageArchipelagoLocation_NotListView();
		controller.InitAndCreate(salvageDef, null, isConfirmed: true);
		__instance.salvageChosen.AddLeftovers(controller.ItemWidget);
		__instance.AllSalvageControllers.Add(controller);
	}
}
