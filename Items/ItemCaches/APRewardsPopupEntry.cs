using BattleTech;
using BattleTech.UI;
using HBS;
using System.Collections.Generic;
using UnityEngine.Assertions;

namespace BattleTechArchipelago;

public class APRewardsPopupEntry : SimGameInterruptManager.Entry {

	public APRewardsPopupEntry(long apId) {
		type = SimGameInterruptManager.InterruptType.RewardsPopup;
		parameters.Add(apId);
	}

	public override bool IsUnique() => true;

	public override bool IsVisible() => true;

	public override bool NeedsFader() => true;

	// TODO If multiple popups are queued, this shows the new items as the exit anim plays
	// Tried and failed to fix the problem:
	//   popup.ClearItems() when closing
	//   popup.popupAnimator.DoRestart instead of DoRewind
	public override void Render() {
		manager.simState.StopPlayMode();
		long apId = (long)parameters[0];

		//RewardsPopup.Show(this.manager.simState, text, 0, new Action(this.Complete));
		RewardsPopup popup = LazySingletonBehavior<UIManager>.Instance.GetOrCreatePopupModule<RewardsPopup>("", true);
		//popup.InitializeData(sim, itemCollectionID, itemCount, closeAction);
		popup.closeAction = Close;
		popup.popupAnimator.DORewind();
		popup.sim = manager.simState;
		popup.dm = manager.simState.DataManager;

		popup.ClearItems();

		bool foundId = ItemCacheData.CACHE_UNLOCKS_BY_AP_ID.TryGetValue(apId, out ItemCacheData.BTItem[] possibleItems);
		if (!foundId) {
			Main.Log.LogError($"No item cache list for AP id {apId}");
			Close();
			return;
		}
		List<ItemCacheData.BTItem> possibleItemBag = new List<ItemCacheData.BTItem>(possibleItems);

		Main.Log.Log($"Creating item cache for AP id {apId}");

		ItemCollectionResult items = new ItemCollectionResult() {
			itemCollectionID = apId.ToString(),
			items = new List<ShopDefItem>(),
			GUID = manager.simState.GenerateSimGameUID()
		};

		for (int i = 0; i < ItemCacheData.DIFFERENT_ITEMS_PER_CACHE; ++i) {
			int possibleItemIndex = UnityEngine.Random.Range(0, possibleItemBag.Count);
			ItemCacheData.BTItem item = possibleItemBag[possibleItemIndex];
			possibleItemBag.RemoveAt(possibleItemIndex);

			Main.Log.Log($"Created item cache reward with BT id {item.id}, type {item.type}, amount {item.amount}");
			// probably items.items is null
			items.items.Add(new ShopDefItem(item.id, item.type, DiscountModifier: 1.0f, Count: item.amount, IsInfinite: false,
				IsDamaged: false, SellCost: 0));
		}
		popup.OnItemsCollected(items);
	}
}
