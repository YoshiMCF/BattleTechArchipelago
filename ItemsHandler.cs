using Archipelago.MultiClient.Net.Models;
using BattleTech;
using BattleTech.Data;
using BattleTech.Framework;
using BattleTech.UI;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Events;

namespace BattleTechArchipelago;

[HarmonyPatch]
public class ItemsHandler : MonoBehaviour {

	// int itemId -> what to do when that item is received from the AP server
	// Populated automatically using the [ItemHandler(id)] attribute
	protected static readonly IReadOnlyDictionary<long, Func<ItemsHandler, bool>> _itemHandlers;

	// Received items that need to be handled at the next opportunity
	protected List<ItemInfo> _itemQueue = new List<ItemInfo>();

	// Already processed items ids, so we don't process them again
	protected List<SerializableItemInfo> _processedItems = new List<SerializableItemInfo>();

	static ItemsHandler() {
		Dictionary<long, Func<ItemsHandler, bool>> itemHandlers = new Dictionary<long, Func<ItemsHandler, bool>>();
		_itemHandlers = itemHandlers;

		MethodInfo[] methods = typeof(ItemsHandler).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
		foreach (MethodInfo method in methods) {
			ItemHandlerAttribute attribute = method.GetCustomAttribute<ItemHandlerAttribute>(inherit: true);
			if (attribute != null) {
				Assert.AreEqual(method.ReturnType, typeof(bool));
				Assert.AreEqual(method.GetParameters().Length, 0);
				Assert.IsFalse(_itemHandlers.ContainsKey(attribute.id));

				Func<ItemsHandler, bool> handler = (ItemsHandler self) => { return (bool)method.Invoke(self, []); };
				itemHandlers.Add(attribute.id, handler);
			}
		}
	}

	public static ItemsHandler Initialize(SaveState saveState) {
		GameObject go = new GameObject(nameof(ItemsHandler), [typeof(ItemsHandler)]);
		DontDestroyOnLoad(go);
		ItemsHandler result = go.GetComponent<ItemsHandler>();

		if (saveState != null) {
			lock (result._processedItems) {
				foreach (string json in saveState.processedItems) {
					result._processedItems.Add(SerializableItemInfo.FromJson(json));
				}

				string processedItemsStr = string.Join(",", result._processedItems);
				Main.Log.LogDebug($"Initialized {result} with {processedItemsStr}");
			}
		}

		return result;
	}

	public void WriteSaveState(SaveState saveState) {
		foreach (SerializableItemInfo item in _processedItems)
			saveState.processedItems.Add(item.ToJson(true));
	}

	void Update() {
		TryHandleItemQueue();
	}

	public void OnItemReceived(ItemInfo item) {
		lock (_processedItems) {
			if (_processedItems.Contains(item.ToSerializable()))
				return;
		}

		lock (_itemQueue)
			_itemQueue.Add(item);
	}

	public void TryHandleItemQueue() {
		lock (_itemQueue) {
			for (int i = 0; i < _itemQueue.Count; ++i) {
				ItemInfo item = _itemQueue[i];

				if (!_itemHandlers.TryGetValue(item.ItemId, out Func<ItemsHandler, bool> itemAction)) {
					Main.Log.LogWarning($"No action found for item id={item.ItemId}, name='{item.ItemName}'");
					_itemQueue.RemoveAt(i);
					--i;
					continue;
				}

				bool handledAction = itemAction(this);
				if (handledAction) {
					Main.Log.Log($"Successfully handled {item.ItemName}");
					_itemQueue.RemoveAt(i);
					--i;
					lock(_processedItems)
						_processedItems.Add(item.ToSerializable());
				}
			}
		}
	}

	#region Tonnage
	const int MAX_MECH_TONNAGE = 100;
	const int MECHS_PER_LANCE = 4;
	const int MAX_LANCE_TONNAGE = MAX_MECH_TONNAGE * MECHS_PER_LANCE;

	protected int _maxLanceTonnage = 50 + 40 + 30 + 20;
	protected int[] _maxMechTonnageBySlot = new int[MECHS_PER_LANCE] { 5, 30, 40, 50 };

	protected bool IncreaseMechSlotTonnage(int slot) {
		int prevValue = _maxMechTonnageBySlot[slot];

		int increment = 10; //ArchipelagoBridge.mechSlotTonnageIncrement;
		_maxMechTonnageBySlot[slot] += increment;

		Main.Log.Log($"Max mech tonnage for slot {slot} increased from {prevValue} to {_maxMechTonnageBySlot[slot]}");
		return true;
	}

	[ItemHandler(1)]
	protected bool IncreaseMechSlot1Tonnage() => IncreaseMechSlotTonnage(0);

	[ItemHandler(2)]
	protected bool IncreaseMechSlot2Tonnage() => IncreaseMechSlotTonnage(1);

	[ItemHandler(3)]
	protected bool IncreaseMechSlot3Tonnage() => IncreaseMechSlotTonnage(2);

	[ItemHandler(4)]
	protected bool IncreaseMechSlot4Tonnage() => IncreaseMechSlotTonnage(3);

	[ItemHandler(5)]
	protected bool IncreaseLanceTonnage() {
		int prevValue = _maxLanceTonnage;

		int increment = 10; //ArchipelagoBridge.lanceTonnageIncrement;
		_maxLanceTonnage += increment;

		Main.Log.Log($"Max lance tonnage increased from {prevValue} to {_maxLanceTonnage}");
		return true;
	}

	[HarmonyPatch(typeof(LanceConfiguratorPanel), nameof(LanceConfiguratorPanel.ValidateLanceTonnage))]
	[HarmonyPrefix]
	static void ValidateLanceTonnage(LanceConfiguratorPanel __instance) {
		ContractOverride contract = __instance.activeContract?.Override;
		if (!UseArchipelagoTonnageRestrictions(contract))
			return;

		int maxLanceTonnage = ArchipelagoBridge.itemsHandler._maxLanceTonnage;
		if (maxLanceTonnage < MAX_LANCE_TONNAGE)
			__instance.lanceMaxTonnage = maxLanceTonnage;

		for (int i = 0; i < __instance.slotMaxTonnages.Length; ++i) {
			int slotMaxTonnage = ArchipelagoBridge.itemsHandler._maxMechTonnageBySlot[i];
			if (slotMaxTonnage < MAX_MECH_TONNAGE)
				__instance.slotMaxTonnages[i] = slotMaxTonnage;
		}
	}

	[HarmonyPatch(typeof(LanceHeaderWidget), nameof(LanceHeaderWidget.SetData))]
	[HarmonyPostfix]
	static void SetData(LanceHeaderWidget __instance, Contract contract) {
		if (!UseArchipelagoTonnageRestrictions(contract?.Override))
			return;

		int maxLanceTonnage = ArchipelagoBridge.itemsHandler._maxLanceTonnage;
		if (maxLanceTonnage >= MAX_LANCE_TONNAGE)
			return;

		__instance.lanceMaxTonnage = maxLanceTonnage;
		Main.Log.LogDebug($"LanceHeaderWidget using AP tonnage {maxLanceTonnage}");
		if (__instance.dropTonnageElement != null)
			__instance.dropTonnageElement.SetActive(true);
		if (__instance.dropTonnageText != null)
			__instance.dropTonnageText.SetText("Maximum {0} Tons", new object[] { maxLanceTonnage });
	}

	[HarmonyPatch(typeof(LanceLoadoutSlot), nameof(LanceLoadoutSlot.SetData))]
	[HarmonyPrefix]
	static void SetData(LanceLoadoutSlot __instance, LanceConfiguratorPanel LC, SimGameState sim, DataManager dataManager, bool useDragAndDrop,
			bool locked, float minTonnage, ref float maxTonnage) {
		int mySlotIndex = -1;
		for (int i = 0; i < LC.loadoutSlots.Length; ++i) {
			if (LC.loadoutSlots[i] == __instance) {
				mySlotIndex = i;
				break;
			}
		}
		Assert.IsTrue(mySlotIndex != -1);

		if (!UseArchipelagoTonnageRestrictions(LC.activeContract?.Override))
			return;

		int apTonnage = ArchipelagoBridge.itemsHandler._maxMechTonnageBySlot[mySlotIndex];
		Main.Log.LogDebug($"LanceLoadoutSlot {mySlotIndex} using AP tonnage {apTonnage}");
		if (apTonnage < MAX_MECH_TONNAGE)
			maxTonnage = apTonnage;
	}

	static bool UseArchipelagoTonnageRestrictions(ContractOverride contract) {
		if (contract == null)
			return true;

		// Ignore Archipelago limits if the contract has any limits defined
		if (contract.lanceMinTonnage > 0 || contract.lanceMaxTonnage > 0)
			return false;

		foreach (float slotMinTonnage in contract.mechMinTonnages) {
			if (slotMinTonnage > 0)
				return false;
		}

		foreach (float slotMaxTonnage in contract.mechMaxTonnages) {
			if (slotMaxTonnage > 0)
				return false;
		}

		if (contract.player1Team.lanceOverrideList.Count > 0)
			return false;

		return true;
	}
	#endregion

	#region Basics
	[ItemHandler(100)]
	protected bool Add1MCash() {
		// See Battletech.SimGameState_Debug.isSimAvailable
		// Not sure if the check for Combat is necessary. Will anything go wrong if we add cash in combat?
		bool canAccessSimGame = UnityGameInstance.BattleTechGame.Simulation != null;// && UnityGameInstance.BattleTechGame.Combat == null;
		if (!canAccessSimGame)
			return false;

		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;
		simGame.AddFunds(1000000, "Archipelago");
		return true;
	}
	#endregion
}
