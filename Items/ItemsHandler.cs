using Archipelago.MultiClient.Net.Models;
using Archipelago.Newtonsoft.Json;
using BattleTech;
using HBS.Collections;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Assertions;

namespace BattleTechArchipelago;

[JsonObject(MemberSerialization.OptIn)]
public class ItemsHandler : MonoBehaviour {

	// long itemId -> what to do when that item is received from the AP server
	// Populated automatically using the [ItemHandler(id)] attribute
	protected static readonly IReadOnlyDictionary<long, Func<ItemsHandler, bool>> _itemHandlers;

	// Items are initially received off the main thread. Store them here until we can deal with them on the main thread.
	private ConcurrentQueue<IndexedItemInfo> _threadedItemQueue = new ConcurrentQueue<IndexedItemInfo>();

	// Received items that have not been awarded yet
	[JsonProperty]
	private List<IndexedItemInfo> _itemQueue = new List<IndexedItemInfo>();

	// Received items that have been processed
	[JsonProperty]
	private List<IndexedItemInfo> _processedItems = new List<IndexedItemInfo>();

	public LanceLoadoutTonnageUtils lanceLoadoutUtils { get; } = new LanceLoadoutTonnageUtils();
	public CombatAbilityUtils combatAbilityUtils { get; } = new CombatAbilityUtils();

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

	void Update() {
		TryHandleItemQueue();
	}

	public void OnItemReceived(ItemInfo item, int index) {
		_threadedItemQueue.Enqueue(new IndexedItemInfo(item, index));
	}

	public void TryHandleItemQueue() {
		while (_threadedItemQueue.TryDequeue(out IndexedItemInfo item))
			_itemQueue.Add(item);

		// Don't even try to process items until the SimGameState is loaded
		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;
		if (simGame == null)
			return;

		for (int i = 0; i < _itemQueue.Count; ++i) {
			IndexedItemInfo item = _itemQueue[i];

			if (_processedItems.Contains(item)) {
				Main.Log.Log($"Already handled {item.itemDisplayName} from {item.locationDisplayName} in {item.locationGame}, slot {item.playerSlot}. Skipping.");
				_itemQueue.RemoveAt(i);
				--i;
				continue;
			}

			if (!_itemHandlers.TryGetValue(item.itemId, out Func<ItemsHandler, bool> itemAction)) {
				Main.Log.LogWarning($"No action found for item id={item.itemId}, name='{item.itemDisplayName}'");
				_itemQueue.RemoveAt(i);
				--i;
				continue;
			}

			bool handledAction = itemAction(this);
			if (handledAction) {
				_itemQueue.RemoveAt(i);
				--i;
				_processedItems.Add(item);
				Main.Log.Log($"Successfully handled {item.itemDisplayName} from {item.locationDisplayName} in {item.locationGame}, slot {item.playerSlot}");
			}
		}
	}

	public bool HasItem(long itemId) {
		foreach (IndexedItemInfo itemInfo in _processedItems) {
			if (itemInfo.itemId == itemId)
				return true;
		}
		return false;
	}

	public int GetItemCount(long itemId) {
		int count = 0;
		foreach (IndexedItemInfo itemInfo in _processedItems) {
			if (itemInfo.itemId == itemId)
				++count;
		}
		return count;
	}

	public int GetLastProcessedItemIndex() {
		return _processedItems.Count > 0 ? _processedItems[_processedItems.Count - 1].index : 0;
	}

	#region Tonnage
	public const long MECH_SLOT_1_TONNAGE_ID = 1;
	[ItemHandler(MECH_SLOT_1_TONNAGE_ID)]
	public bool IncreaseMechSlot1Tonnage() => true;

	public const long MECH_SLOT_2_TONNAGE_ID = 2;
	[ItemHandler(MECH_SLOT_2_TONNAGE_ID)]
	public bool IncreaseMechSlot2Tonnage() => true;

	public const long MECH_SLOT_3_TONNAGE_ID = 3;
	[ItemHandler(MECH_SLOT_3_TONNAGE_ID)]
	public bool IncreaseMechSlot3Tonnage() => true;

	public const long MECH_SLOT_4_TONNAGE_ID = 4;
	[ItemHandler(MECH_SLOT_4_TONNAGE_ID)]
	public bool IncreaseMechSlot4Tonnage() => true;

	public const long LANCE_TONNAGE_ID = 5;
	[ItemHandler(LANCE_TONNAGE_ID)]
	public bool IncreaseLanceTonnage() => true;

	public static readonly long[] MECH_SLOT_TONNAGE_IDS =
		[MECH_SLOT_1_TONNAGE_ID, MECH_SLOT_2_TONNAGE_ID, MECH_SLOT_3_TONNAGE_ID, MECH_SLOT_4_TONNAGE_ID];
	// 0-indexed
	public int GetMechSlotTonnage(int slot) {
		Assert.IsTrue(0 <= slot && slot < Constants.MECHS_PER_LANCE);
		int slotTonnageItemCount = GetItemCount(MECH_SLOT_TONNAGE_IDS[slot]);
		return Mathf.Min(ArchipelagoBridge.instance.GetStartingMechSlotTonnage(slot) + slotTonnageItemCount * Constants.MECH_TONNAGE_INCREMENT,
			Constants.MAX_MECH_TONNAGE);
	}

	public int GetLanceTonnage() {
		int lanceTonnageItemCount = GetItemCount(LANCE_TONNAGE_ID);
		return Mathf.Min(ArchipelagoBridge.instance.GetStartingLanceTonnage() + lanceTonnageItemCount * Constants.LANCE_TONNAGE_INCREMENT,
			Constants.MAX_LANCE_TONNAGE);
	}
	#endregion

	#region Basics
	[ItemHandler(100)]
	public bool AddCash() {
		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;

		int prevCash = simGame.Funds;

		// AddFunds will throw an exception if UX is not attached to SimGameState.
		simGame.AddFunds(ArchipelagoBridge.instance.GetCashRewardAmount(), nameof(BattleTechArchipelago), updateBurndown: simGame.UXAttached);

		Main.Log.Log($"Added {ArchipelagoBridge.instance.GetCashRewardAmount()}, changing funds from {prevCash} to {simGame.Funds}");
		return true;
	}

	[ItemHandler(101)]
	public bool AddPilotXP() {
		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;

		if (simGame.Commander == null)
			return false;

		simGame.Commander.AddExperience(0, nameof(BattleTechArchipelago), ArchipelagoBridge.instance.GetPilotXPRewardAmount());
		foreach (Pilot pilot in simGame.PilotRoster)
			pilot.AddExperience(0, nameof(BattleTechArchipelago), ArchipelagoBridge.instance.GetPilotXPRewardAmount());

		Main.Log.Log($"Added {ArchipelagoBridge.instance.GetPilotXPRewardAmount()} XP to all pilots");
		return true;
	}
	#endregion

	#region Items for sale
	private bool AddItemsForSale(long apId) {
		StarSystem system = UnityGameInstance.BattleTechGame.Simulation.CurSystem;
		if (system != null && ShopUtils.GetAPShopId(system.Def).HasValue)
			ShopUtils.AddItemsForSale(system.FactionShop, apId);

		return true;
	}

	public const long LIGHT_MECHS_FOR_SALE = 200;
	[ItemHandler(LIGHT_MECHS_FOR_SALE)]
	public bool AddLightMechsForSale() => AddItemsForSale(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long MEDIUM_MECHS_FOR_SALE = 201;
	[ItemHandler(MEDIUM_MECHS_FOR_SALE)]
	public bool AddMediumMechsForSale() => AddItemsForSale(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long HEAVY_MECHS_FOR_SALE = 202;
	[ItemHandler(HEAVY_MECHS_FOR_SALE)]
	public bool AddHeavyMechsForSale() => AddItemsForSale(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long ASSAULT_MECHS_FOR_SALE = 203;
	[ItemHandler(ASSAULT_MECHS_FOR_SALE)]
	public bool AddAssaultMechsForSale() => AddItemsForSale(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long ROYAL_MECHS_FOR_SALE = 204;
	[ItemHandler(ROYAL_MECHS_FOR_SALE)]
	public bool AddRoyalMechsForSale() => AddItemsForSale(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long ENERGY_WEAPONS_FOR_SALE = 205;
	[ItemHandler(ENERGY_WEAPONS_FOR_SALE)]
	public bool AddEnergyWeaponsForSale() => AddItemsForSale(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long MISSILE_WEAPONS_FOR_SALE = 206;
	[ItemHandler(MISSILE_WEAPONS_FOR_SALE)]
	public bool AddMissileWeaponsForSale() => AddItemsForSale(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long BALLISTIC_WEAPONS_FOR_SALE = 207;
	[ItemHandler(BALLISTIC_WEAPONS_FOR_SALE)]
	public bool AddBallisticWeaponsForSale() => AddItemsForSale(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long SUPPORT_WEAPONS_FOR_SALE = 208;
	[ItemHandler(SUPPORT_WEAPONS_FOR_SALE)]
	public bool AddSupportWeaponsForSale() => AddItemsForSale(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long MISC_WEAPONS_FOR_SALE = 209;
	[ItemHandler(MISC_WEAPONS_FOR_SALE)]
	public bool AddMiscWeaponsForSale() => AddItemsForSale(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long MELEE_EQUIPMENT_FOR_SALE = 210;
	[ItemHandler(MELEE_EQUIPMENT_FOR_SALE )]
	public bool AddMeleeEquipmentForSale() => AddItemsForSale(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long COOLING_EQUIPMENT_FOR_SALE = 211;
	[ItemHandler(COOLING_EQUIPMENT_FOR_SALE )]
	public bool AddCoolingEquipmentForSale() => AddItemsForSale(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long MISC_EQUIPMENT_FOR_SALE = 212;
	[ItemHandler(MISC_EQUIPMENT_FOR_SALE )]
	public bool AddMiscEquipmentForSale() => AddItemsForSale(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long FIRST_ITEM_FOR_SALE_AP_ID = LIGHT_MECHS_FOR_SALE;
	public const long LAST_ITEM_FOR_SALE_AP_ID = MISC_EQUIPMENT_FOR_SALE;
	public IEnumerable<long> GetAllItemForSaleAPIds() {
		foreach (IndexedItemInfo item in _processedItems) {
			if (FIRST_ITEM_FOR_SALE_AP_ID <= item.itemId && item.itemId <= LAST_ITEM_FOR_SALE_AP_ID)
				yield return item.itemId;
		}
	}
	#endregion

	#region Item caches
	private bool AddItemCache(long apId) {
		// There's a null ref exception coming from this function
		// when a weapon cache is received as part of a secondary objective location (contracts and salvage will probably trigger it too)
		SimGameState simState = UnityGameInstance.BattleTechGame.Simulation;

		// from SimGameInterruptManager.CouldDisplay()
		// do NOT use null conditional member access operators (x?.y) on Unity objects!
		// https://stackoverflow.com/questions/56875706/how-am-i-misusing-the-null-coalescing-operator-is-this-evaluating-null-correc
		bool canShowCache = true;
		if (simState.TravelManager != null)
			canShowCache &= !simState.TravelManager.InTransition;
		if (simState.ConversationManager != null)
			canShowCache &= !simState.ConversationManager.IsOn;
		canShowCache &= !simState.VideoPlayerActive;
		if (simState.CharacterCreation != null)
			canShowCache &= !simState.CharacterCreation.isActiveAndEnabled;
		canShowCache &= simState.Credits == null;
		canShowCache &= !simState.Saving;
		if (simState.RoomManager != null && simState.RoomManager.MechBayRoom != null && simState.RoomManager.MechBayRoom.mechBay != null)
			// mechLabOpen internally checks mechBay.mechLab != null, but it's possible for mechBay to be null e.g. when salvage is confirmed
			canShowCache &= !simState.RoomManager.MechBayRoom.mechLabOpen;

		if (simState.InterruptQueue == null) {
			canShowCache = false;
		} else {
			canShowCache &= !simState.InterruptQueue.IsFaderOn;
			canShowCache &= !simState.InterruptQueue.IsOpen;
			canShowCache &= !simState.InterruptQueue.HasQueue;
		}

		canShowCache &= UnityGameInstance.BattleTechGame.Combat == null;

		if (canShowCache) {
			APRewardsPopupEntry entry = new APRewardsPopupEntry(apId);
			simState.InterruptQueue.AddInterrupt(entry);
		}

		return canShowCache;
	}

	public const long ENERGY_WEAPON_CACHE_ID = 300;
	[ItemHandler(ENERGY_WEAPON_CACHE_ID)]
	public bool AddEnergyWeaponCache() => AddItemCache(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long MISSILE_WEAPON_CACHE_ID = 301;
	[ItemHandler(MISSILE_WEAPON_CACHE_ID)]
	public bool AddMissileWeaponCache() => AddItemCache(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long BALLISTIC_WEAPON_CACHE_ID = 302;
	[ItemHandler(BALLISTIC_WEAPON_CACHE_ID)]
	public bool AddBallisticWeaponCache() => AddItemCache(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long SUPPORT_WEAPON_CACHE_ID = 303;
	[ItemHandler(SUPPORT_WEAPON_CACHE_ID)]
	public bool AddSupportWeaponCache() => AddItemCache(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long MISC_WEAPON_CACHE_ID = 304;
	[ItemHandler(MISC_WEAPON_CACHE_ID)]
	public bool AddMiscWeaponCache() => AddItemCache(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long MELEE_EQUIPMENT_CACHE_ID = 305;
	[ItemHandler(MELEE_EQUIPMENT_CACHE_ID)]
	public bool AddMeleeEquipmentCache() => AddItemCache(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long COOLING_EQUIPMENT_CACHE_ID = 306;
	[ItemHandler(COOLING_EQUIPMENT_CACHE_ID)]
	public bool AddCoolingEquipmentCache() => AddItemCache(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	public const long MISC_EQUIPMENT_CACHE_ID = 307;
	[ItemHandler(MISC_EQUIPMENT_CACHE_ID)]
	public bool AddMiscEquipmentCache() => AddItemCache(MethodBase.GetCurrentMethod().GetCustomAttribute<ItemHandlerAttribute>().id);

	#endregion

	#region Ship and pilot upgrades
	[ItemHandler(400)]
	public bool AddMorale() {
		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;

		int prevMorale = simGame.Morale;

		// AddMorale will throw an exception if UX is not attached to SimGameState.
		if (simGame.UXAttached) {
			simGame.AddMorale(ArchipelagoBridge.instance.GetMoraleRewardAmount(), nameof(BattleTechArchipelago));
		} else {
			Statistic stat = simGame.CompanyStats.GetOrCreateStatistic(SimGameState.COMPANYSTAT_MORALE, simGame.Constants.Story.StartingMorale,
				new Statistic.Validator<int>(simGame.MinimumZeroMaximumFiftyValidator<int>));
			simGame.CompanyStats.Int_Add(stat, ArchipelagoBridge.instance.GetMoraleRewardAmount());
		}

		Main.Log.Log($"Added {ArchipelagoBridge.instance.GetMoraleRewardAmount()}, changing morale from {prevMorale} to {simGame.Morale}");
		return true;
	}

	[ItemHandler(401)]
	public bool AddHighSpirits() {
		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;

		if (simGame.PilotRoster.Count == 0) {
			Main.Log.Log($"No pilots to add high spirits");
			return true;
		}

		Pilot randomPilot = simGame.PilotRoster[UnityEngine.Random.Range(0, simGame.PilotRoster.Count)];
		int duration = ArchipelagoBridge.instance.GetHighSpiritsRewardDuration();
		SimGameEventResult evt = new SimGameEventResult {
			Scope = EventScope.MechWarrior,
			AddedTags = new TagSet(items: Pilot.PILOTDEFTAG_HIGH_MORALE), // specify items to avoid the single string tagFile constructor
			TemporaryResult = true,
			ResultDuration = duration
		};
		SimGameState.ApplySimGameEventResult(evt, [ randomPilot ]);

		Main.Log.Log($"Set {Pilot.PILOTDEFTAG_HIGH_MORALE} on {randomPilot.Name} for {duration} days");
		return true;
	}

	private static readonly string[] TECH_POINT_UPGRADES = {
		"argo_mechBay_scaffolding",
		"argo_mechBay_refitHarness",
		"argo_mechBay_automation1",
		"argo_mechBay_automation2",
		"argo_mechBay_machineShop"
	};
	[ItemHandler(402)]
	public bool AddTechPoints() {
		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;

		foreach (string upgrade in TECH_POINT_UPGRADES) {
			if (!simGame.CompanyTags.Contains(upgrade)) {
				// Add the tag for the next Argo upgrade in the list. These are used by events.
				simGame.CompanyTags.Add(upgrade);
				Main.Log.Log($"Added upgrade tag {upgrade}");
				break;
			}
		}

		Statistic stat = simGame.CompanyStats.GetOrCreateStatistic("MechTechSkill", simGame.Constants.Story.StartingMechTechSkill);
		int prevTechPoints = simGame.MechTechSkill;
		simGame.CompanyStats.Int_Add(stat, ArchipelagoBridge.instance.GetTechPointsRewardAmount()); // TODO should probably use ModifyStatistic

		Main.Log.Log($"Added {ArchipelagoBridge.instance.GetTechPointsRewardAmount()}, changing tech points from {prevTechPoints} to {simGame.MechTechSkill}");
		return true;
	}

	[ItemHandler(403)]
	public bool AddMechBays() {
		const int MAX_MECH_PODS = 3;

		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;

		Statistic podsStat = simGame.CompanyStats.GetOrCreateStatistic(simGame.Constants.Story.MechBayPodsID,
			simGame.Constants.Story.StartingMechPods);
		Statistic mechsStat = simGame.CompanyStats.GetOrCreateStatistic("MechBayPods_Display",
			simGame.Constants.Story.StartingMechPods * simGame.Constants.Story.MaxMechsPerPod);
		int prevPodCount = podsStat.Value<int>();
		int prevMechCount = simGame.GetMaxActiveMechs();

		if (prevPodCount < MAX_MECH_PODS) {
			simGame.CompanyStats.Int_Add(podsStat, 1);
			int newPodCount = podsStat.Value<int>();
			Main.Log.Log($"Added 1 mech pod, changing mech pods from {prevPodCount} to {newPodCount}");

			simGame.CompanyStats.Int_Add(mechsStat, simGame.Constants.Story.MaxMechsPerPod);
			int newMechCount = simGame.GetMaxActiveMechs();
			Main.Log.Log($"Added {simGame.Constants.Story.MaxMechsPerPod} max mechs, changing max mechs from {prevMechCount} to {newMechCount}");

			if (newPodCount == 3) {
				const string MECH_BAY_3 = "argo_mechBay3";
				simGame.CompanyTags.Add(MECH_BAY_3);
				Main.Log.Log($"Added upgrade tag {MECH_BAY_3}");
			} else if (newPodCount == 2) {
				const string MECH_BAY_2 = "argo_mechBay2";
				simGame.CompanyTags.Add(MECH_BAY_2);
				Main.Log.Log($"Added upgrade tag {MECH_BAY_2}");
			}
		}

		return true;
	}

	private static readonly string[] MED_BAY_UPGRADES = {
		"argo_medBay2",
		"argo_medBay3",
		"argo_medbay_hospital"
	};
	[ItemHandler(404)]
	public bool AddMedPoints() {
		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;

		foreach (string upgrade in MED_BAY_UPGRADES) {
			if (!simGame.CompanyTags.Contains(upgrade)) {
				// Add the tag for the next Argo upgrade in the list. These are used by events.
				simGame.CompanyTags.Add(upgrade);
				Main.Log.Log($"Added upgrade tag {upgrade}");
				break;
			}
		}

		// Techinically the hospital bay reduces IncapacitedDeathChange and LethalDeathChance by 5% each.
		// ¯\_(ツ)_/¯

		Statistic stat = simGame.CompanyStats.GetOrCreateStatistic("MedTechSkill", simGame.Constants.Story.StartingMedTechSkill);
		int prevMedPoints = simGame.MedTechSkill;
		simGame.CompanyStats.Int_Add(stat, ArchipelagoBridge.instance.GetMedPointsRewardAmount());

		Main.Log.Log($"Added {ArchipelagoBridge.instance.GetMedPointsRewardAmount()} med points, changing med points from {prevMedPoints} to {simGame.MedTechSkill}");
		return true;
	}

	[ItemHandler(405)]
	public bool AddPilotBerths() {
		const int MAX_PILOT_PODS = 3;

		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;

		Statistic podsStat = simGame.CompanyStats.GetOrCreateStatistic(simGame.Constants.Story.BarracksPodsID,
			simGame.Constants.Story.StartingBarrackPods);
		Statistic pilotsStat = simGame.CompanyStats.GetOrCreateStatistic("BarracksPods_Display",
			simGame.Constants.Story.StartingBarrackPods * simGame.Constants.Story.MaxMechWarriorsPerPod);
		int prevPodCount = podsStat.Value<int>();
		int prevPilotCount = simGame.GetMaxMechWarriors();

		if (prevPodCount < MAX_PILOT_PODS) {
			simGame.CompanyStats.Int_Add(podsStat, 1);
			int newPodCount = podsStat.Value<int>();
			Main.Log.Log($"Added 1 pilot pod, changing pilot pods from {prevPodCount} to {newPodCount}");

			simGame.CompanyStats.Int_Add(pilotsStat, simGame.Constants.Story.MaxMechWarriorsPerPod);
			int newPilotCount = simGame.GetMaxMechWarriors();
			Main.Log.Log($"Added {simGame.Constants.Story.MaxMechWarriorsPerPod} max pilots, changing max pilots from {prevPilotCount} to {newPilotCount}");

			if (newPodCount == 3) {
				const string POD_3 = "argo_pod3";
				simGame.CompanyTags.Add(POD_3);
				Main.Log.Log($"Added upgrade tag {POD_3}");
			} else if (newPodCount == 2) {
				const string POD_2 = "argo_pod2";
				simGame.CompanyTags.Add(POD_2);
				Main.Log.Log($"Added upgrade tag {POD_2}");
			}
		}

		return true;
	}

	private static readonly string[] TRAINING_MODULE_UPGRADES = {
		"argo_trainingModule1",
		"argo_trainingModule2",
		"argo_trainingModule3",
	};
	[ItemHandler(406)]
	public bool AddTrainingXPPerDay() {
		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;

		foreach (string upgrade in TRAINING_MODULE_UPGRADES) {
			if (!simGame.CompanyTags.Contains(upgrade)) {
				// Add the tag for the next Argo upgrade in the list. These are used by events.
				simGame.CompanyTags.Add(upgrade);
				Main.Log.Log($"Added upgrade tag {upgrade}");
				break;
			}
		}

		Statistic stat = simGame.CompanyStats.GetOrCreateStatistic(SimGameState.COMPANYSTAT_DAILY_XP, simGame.Constants.Story.StartingPassiveXPGain);
		int prevXPPerDay = stat.Value<int>();
		simGame.CompanyStats.Int_Add(stat, ArchipelagoBridge.instance.GetXPPerDayRewardAmount());

		Main.Log.Log($"Added {ArchipelagoBridge.instance.GetXPPerDayRewardAmount()} XP per day, changing XP per day from {prevXPPerDay} to {stat.Value<int>()}");
		return true;
	}

	[ItemHandler(407)]
	public bool AddTrainingMaxXP() {
		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;

		foreach (string upgrade in TRAINING_MODULE_UPGRADES) {
			if (!simGame.CompanyTags.Contains(upgrade)) {
				// Add the tag for the next Argo upgrade in the list. These are used by events.
				simGame.CompanyTags.Add(upgrade);
				Main.Log.Log($"Added upgrade tag {upgrade}");
				break;
			}
		}

		Statistic stat = simGame.CompanyStats.GetOrCreateStatistic(SimGameState.COMPANYSTAT_XP_CAP, simGame.Constants.Story.StartingPassiveXPGainCap);
		int prevXPCap = stat.Value<int>();
		simGame.CompanyStats.Int_Add(stat, ArchipelagoBridge.instance.GetXPCapRewardAmount());

		Main.Log.Log($"Added {ArchipelagoBridge.instance.GetXPCapRewardAmount()} XP cap, changing XP cap from {prevXPCap} to {stat.Value<int>()}");
		return true;
	}

	// BattleTech_Data/StreamingAssets/data/shipUpgrades
	private readonly record struct IdAndMorale(string id, int morale);
	// Upgrade these in any order first...
	private static readonly IdAndMorale[] REC_ROOM_TIER_1_UPGRADES = {
		new IdAndMorale("argo_rec_lounge1", 1),
		new IdAndMorale("argo_rec_library1", 1)
	};
	// ... then the rest of the upgrades in any order
	private static readonly IdAndMorale[] REC_ROOM_TIER_2_UPGRADES = {
		new IdAndMorale("argo_rec_lounge2", 1),
		new IdAndMorale("argo_rec_gym", 1),
		new IdAndMorale("argo_rec_hydroponics", 1),
		new IdAndMorale("argo_rec_library2", 1),
		new IdAndMorale("argo_rec_arcade", 2),
		new IdAndMorale("argo_rec_pool", 2)
	};
	private static readonly IdAndMorale[][] REC_ROOMS = { REC_ROOM_TIER_1_UPGRADES, REC_ROOM_TIER_2_UPGRADES };
	[ItemHandler(408)]
	public bool AddRecRoom() {
		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;

		foreach (IdAndMorale[] rooms in REC_ROOMS) {
			HashSet<IdAndMorale> roomSet = new HashSet<IdAndMorale>(rooms);
			while (roomSet.Count > 0) {
				IdAndMorale room = roomSet.GetRandomElement();
				if (simGame.CompanyTags.Contains(room.id)) {
					roomSet.Remove(room);
				} else {
					simGame.CompanyTags.Add(room.id);
					Main.Log.Log($"Added upgrade tag {room.id}");

					// This calls SGRoomManager.RefreshDisplay(), which may not have loaded its
					// subcomponents if we call this while loading into a game. Need to hold off on adding items while loading.
					//simGame.AddMorale(room.morale, nameof(BattleTechArchipelago));
					// For now, just add morale without refreshing anything.
					Statistic stat = simGame.CompanyStats.GetOrCreateStatistic(SimGameState.COMPANYSTAT_MORALE, simGame.Constants.Story.StartingMorale);
					simGame.CompanyStats.Int_Add(stat, room.morale);
					Main.Log.Log($"Added {room.morale} morale");
					return true;
				}
			}
		}

		AddMorale();
		Main.Log.Log($"Out of rec rooms, added morale instead");
		return true;
	}

	private static readonly string[] DRIVE_UPGRADES = {
		"argo_drive1",
		"argo_drive2"
	};
	[ItemHandler(409)]
	public bool AddArgoDriveSpeed() {
		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;

		Statistic multiplierStat = simGame.CompanyStats.GetOrCreateStatistic(simGame.Constants.Story.DriveTravelID,
			simGame.Constants.Story.StartingDriveMod);
		Statistic displayStat = simGame.CompanyStats.GetOrCreateStatistic("DriveTravelMultiplier_Display", 0.0f);
		float prevMultiplier = multiplierStat.Value<float>();
		float prevDisplay = displayStat.Value<float>();

		simGame.CompanyStats.Float_Multiply(multiplierStat, ArchipelagoBridge.instance.GetArgoDriveSpeedMultiplier());
		float newMultiplier = multiplierStat.Value<float>();
		Main.Log.Log($"Multiplied travel time by {ArchipelagoBridge.instance.GetArgoDriveSpeedMultiplier()}, changing drive travel multiplier from {prevMultiplier} to {newMultiplier}");

		float newDisplay = Mathf.Round((1.0f - newMultiplier) * 100.0f);
		simGame.CompanyStats.Set(displayStat, newDisplay);
		Main.Log.Log($"Changed travel display from {prevDisplay} to {newDisplay}");

		foreach (string upgrade in DRIVE_UPGRADES) {
			if (!simGame.CompanyTags.Contains(upgrade)) {
				// Add the tag for the next Argo upgrade in the list. These are used by events.
				simGame.CompanyTags.Add(upgrade);
				Main.Log.Log($"Added upgrade tag {upgrade}");
				break;
			}
		}

		return true;
	}

	/* TODO
	[ItemHandler(410)]
	public bool AddBlackMarketAccess() {

	}
	*/
	#endregion

	#region Abilities
	public const long JUMP_JETS_ITEM_ID = 500;
	[ItemHandler(JUMP_JETS_ITEM_ID)]
	public bool UnlockJumpJets() => true;

	public const long PRECISION_SHOT_ITEM_ID = 501;
	[ItemHandler(PRECISION_SHOT_ITEM_ID)]
	public bool UnlockPrecisionShot() => true;

	public const long VIGILANCE_ITEM_ID = 502;
	[ItemHandler(VIGILANCE_ITEM_ID)]
	public bool UnlockVigilance() => true;

	public const long MULTI_TARGET_ITEM_ID = 503;
	[ItemHandler(MULTI_TARGET_ITEM_ID)]
	public bool UnlockMultiTarget() => true;

	public const long BREACHING_SHOT_ITEM_ID = 504;
	[ItemHandler(BREACHING_SHOT_ITEM_ID)]
	public bool UnlockBreachingShot() => true;

	public const long BULWARK_ITEM_ID = 505;
	[ItemHandler(BULWARK_ITEM_ID)]
	public bool UnlockBulwark() => true;

	public const long COOLANT_VENT_ITEM_ID = 506;
	[ItemHandler(COOLANT_VENT_ITEM_ID)]
	public bool UnlockCoolantVent() => true;

	public const long SURE_FOOTING_ITEM_ID = 507;
	[ItemHandler(SURE_FOOTING_ITEM_ID)]
	public bool UnlockSureFooting() => true;

	public const long ACE_PILOT_ITEM_ID = 508;
	[ItemHandler(ACE_PILOT_ITEM_ID)]
	public bool UnlockAcePilot() => true;

	public const long SENSOR_LOCK_ITEM_ID = 509;
	[ItemHandler(SENSOR_LOCK_ITEM_ID)]
	public bool UnlockSensorLock() => true;

	public const long MASTER_TACTICIAN_ITEM_ID = 510;
	[ItemHandler(MASTER_TACTICIAN_ITEM_ID)]
	public bool UnlockMasterTactician() => true;

	public int GetPrecisionShotCostModifier() {
		int precisionShotItemCount = Mathf.Max(GetItemCount(PRECISION_SHOT_ITEM_ID), 1);
		return Constants.BASE_RESOLVE_ABILITY_COST_MODIFIER - (precisionShotItemCount - 1) * Constants.RESOLVE_ABILITY_COST_REDUCTION_PER_ITEM;
	}

	public int GetVigilanceCostModifier() {
		int vigilanceItemCount = Mathf.Max(GetItemCount(VIGILANCE_ITEM_ID), 1);
		return Constants.BASE_RESOLVE_ABILITY_COST_MODIFIER - (vigilanceItemCount - 1) * Constants.RESOLVE_ABILITY_COST_REDUCTION_PER_ITEM;
	}

	public float GetBulwarkDamageReduction() {
		int bulwarkItemCount = Mathf.Max(GetItemCount(BULWARK_ITEM_ID), 1);
		return Constants.BASE_BULWARK_DAMAGE_REDUCTION + (bulwarkItemCount - 1) * Constants.ADDITIONAL_BULWARK_DAMAGE_REDUCTION_PER_ITEM;
	}

	public int GetSensorLockImpairedStacks() {
		return Mathf.Max(GetItemCount(SENSOR_LOCK_ITEM_ID), 1);
	}

	public int GetSensorLockPipsStripped() {
		return Mathf.Max(GetItemCount(SENSOR_LOCK_ITEM_ID), 1);
	}

	public int GetCoolantVentHeatReduction() {
		int coolantVentItemCount = Mathf.Max(GetItemCount(COOLANT_VENT_ITEM_ID), 1);
		return Constants.BASE_COOLANT_VENT_HEAT_REDUCTION + (coolantVentItemCount - 1) * Constants.ADDITIONAL_COOLANT_VENT_HEAT_REDOUCTION_PER_ITEM;
	}
	#endregion

	#region Progressive passives
	public const long COVER_DAMAGE_REDUCTION_ITEM_ID = 600;
	[ItemHandler(COVER_DAMAGE_REDUCTION_ITEM_ID)]
	public bool AddCoverDamageReduction() => true;

	public const long GUARDED_DAMAGE_REDUCTION_ITEM_ID = 601;
	[ItemHandler(GUARDED_DAMAGE_REDUCTION_ITEM_ID)]
	public bool AddGuardedDamageReduction() => true;

	/* // NYI
	public const long RESOLVE_PER_KILL_ITEM_ID = 602;
	[ItemHandler(RESOLVE_PER_KILL_ITEM_ID)]
	public bool AddResolvePerKill() => true;
	*/

	public const long AMMO_BIN_CAPACITY_ITEM_ID = 603;
	[ItemHandler(AMMO_BIN_CAPACITY_ITEM_ID)]
	public bool AddAmmoBinCapacity() => true;

	public float GetCoverDamageReduction() {
		int coverItemCount = GetItemCount(COVER_DAMAGE_REDUCTION_ITEM_ID);
		return Constants.BASE_COVER_DAMAGE_REDUCTION + coverItemCount * Constants.ADDITIONAL_COVER_DAMAGE_REDUCTION_PER_ITEM;
	}

	public float GetGuardedDamageReduction() {
		int guardedItemCount = GetItemCount(GUARDED_DAMAGE_REDUCTION_ITEM_ID);
		return Constants.BASE_GUARDED_DAMAGE_REDUCTION + guardedItemCount * Constants.ADDITIONAL_GUARDED_DAMAGE_REDUCTION_PER_ITEM;
	}

	public int GetAmmoBinCapacity(int defaultCapacity) {
		int upgradeCount = GetItemCount(AMMO_BIN_CAPACITY_ITEM_ID);
		return Mathf.CeilToInt(defaultCapacity *
			(Constants.MIN_AMMO_CAPACITY_MULTIPLIER + upgradeCount * Constants.AMMO_CAPACITY_MULTIPLIER_PER_UPGRADE));
	}
	#endregion
}
