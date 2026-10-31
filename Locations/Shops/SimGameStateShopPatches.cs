using Archipelago.MultiClient.Net.Models;
using BattleTech;
using BattleTech.UI;
using HarmonyLib;
using System.Collections;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class SimGameStateShopPatches {

	[HarmonyPatch(typeof(SimGameState), nameof(SimGameState.AddFromShopDefItem))]
	[HarmonyPrefix]
	public static bool AddFromShopDefItem(SimGameState __instance, ShopDefItem item, bool useCount, int cost, SimGamePurchaseMessage.TransactionType transactionType) {
		if (item.Type != ShopUtils.AP_SHOP_ITEM_TYPE)
			return true;

		long apId = long.Parse(item.ID);
		ArchipelagoBridge.instance.locationsHandler.CompleteShopLocationCheck(apId);

		if (!ArchipelagoBridge.instance.AutoScoutShopLocations()) {
			ArchipelagoBridge.instance.ScoutLocation(apId);
			ArchipelagoBridge.instance.StartCoroutine(WaitForPurchasedItemInfo(apId));
		}

		return false; // default implementation will throw given ShopItemType.None
	}

	private static readonly GenericPopupButtonSettings BUTTON_SETTINGS = new GenericPopupButtonSettings() { Content = "OK", CloseOnPress = true };
	public static IEnumerator WaitForPurchasedItemInfo(long apId) {
		SerializableItemInfo scoutedItem = null;
		do {
			yield return null;
		} while (!ArchipelagoBridge.instance.scoutedLocations.TryGetValue(apId, out scoutedItem));

		string info = $"You have purchased:\n{scoutedItem.ItemDisplayName} for {scoutedItem.Player.Name}";
		UnityGameInstance.BattleTechGame.Simulation.InterruptQueue.QueueGenericPopup("Archipelago", info, BUTTON_SETTINGS);
	}
}
