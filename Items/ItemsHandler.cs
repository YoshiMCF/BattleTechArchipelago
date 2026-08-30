using Archipelago.MultiClient.Net.Models;
using BattleTech;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Assertions;

namespace BattleTechArchipelago;

public class ItemsHandler : MonoBehaviour {

	// int itemId -> what to do when that item is received from the AP server
	// Populated automatically using the [ItemHandler(id)] attribute
	protected static readonly IReadOnlyDictionary<long, Func<ItemsHandler, bool>> _itemHandlers;

	// Received items that need to be handled at the next opportunity
	protected List<ItemInfo> _itemQueue = new List<ItemInfo>();

	// Already processed items ids, so we don't process them again
	protected List<SerializableItemInfo> _processedItems = new List<SerializableItemInfo>();

	public LanceLoadoutUtils lanceLoadoutUtils { get; init; } = new LanceLoadoutUtils();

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

			result.lanceLoadoutUtils.Load(saveState);
		}

		return result;
	}

	public void SetupInitialState() {
		Main.Log.LogDebug("Setting up initial state");
		lanceLoadoutUtils.SetupInitialState();
	}

	public void WriteSaveState(SaveState saveState) {
		lock(_processedItems) {
			foreach (SerializableItemInfo item in _processedItems)
				saveState.processedItems.Add(item.ToJson(true));
		}

		lanceLoadoutUtils.Save(saveState);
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
	[ItemHandler(1)]
	protected bool IncreaseMechSlot1Tonnage() {
		lanceLoadoutUtils.IncreaseMechSlotTonnage(0);
		return true;
	}

	[ItemHandler(2)]
	protected bool IncreaseMechSlot2Tonnage() {
		lanceLoadoutUtils.IncreaseMechSlotTonnage(1);
		return true;
	}

	[ItemHandler(3)]
	protected bool IncreaseMechSlot3Tonnage() {
		lanceLoadoutUtils.IncreaseMechSlotTonnage(2);
		return true;
	}

	[ItemHandler(4)]
	protected bool IncreaseMechSlot4Tonnage() {
		lanceLoadoutUtils.IncreaseMechSlotTonnage(3);
		return true;
	}

	[ItemHandler(5)]
	protected bool IncreaseLanceTonnage() {
		lanceLoadoutUtils.IncreaseLanceTonnage();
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
