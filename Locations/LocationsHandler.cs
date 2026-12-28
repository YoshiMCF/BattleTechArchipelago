using Archipelago.Newtonsoft.Json;
using BattleTech;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Assertions;

namespace BattleTechArchipelago;

[JsonObject(MemberSerialization.OptIn)]
public class LocationsHandler : MonoBehaviour {

	// int locationId -> function that returns true if the check has succeeded
	// Populated automatically using the [LocationHandler(id)] attribute
	protected static readonly IReadOnlyDictionary<long, Func<LocationsHandler, bool>> _locationHandlers;

	// Locations that have been checked and no longer need to be checked again
	[JsonProperty]
	public HashSet<long> checkedLocations = new HashSet<long>();

	// Map of contract location id to how many contracts have been completed towards that goal
	[JsonProperty]
	private Dictionary<long, int> _completedContracts = new Dictionary<long, int>();
	public IReadOnlyDictionary<long, int> completedContracts => _completedContracts;

	[JsonProperty]
	private int _completedSecondaryObjectives;

	static LocationsHandler() {
		Dictionary<long, Func<LocationsHandler, bool>> locationHandlers = new Dictionary<long, Func<LocationsHandler, bool>>();
		_locationHandlers = locationHandlers;

		MethodInfo[] methods = typeof(LocationsHandler).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
		foreach (MethodInfo method in methods) {
			LocationHandlerAttribute attribute = method.GetCustomAttribute<LocationHandlerAttribute>(inherit: true);
			if (attribute != null) {
				Assert.AreEqual(method.ReturnType, typeof(bool));
				Assert.AreEqual(method.GetParameters().Length, 0);
				Assert.IsFalse(_locationHandlers.ContainsKey(attribute.id1));

				Func<LocationsHandler, bool> handler = (LocationsHandler self) => { return (bool)method.Invoke(self, []); };
				locationHandlers.Add(attribute.id1, handler);

				if (attribute.id2.HasValue) {
					long id2 = attribute.id2.Value;
					Assert.IsFalse(_locationHandlers.ContainsKey(id2));
					locationHandlers.Add(id2, handler);
				}
			}
		}
	}

	public void DoChecks() {
		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;
		if (simGame == null)
			return;

		foreach (KeyValuePair<long, Func<LocationsHandler, bool>> kvp in _locationHandlers) {
			if (checkedLocations.Contains(kvp.Key))
				continue;

			if (kvp.Value(this)) {
				ArchipelagoBridge.instance.CompleteLocationCheck(kvp.Key);
				checkedLocations.Add(kvp.Key);
			}
		}
	}

	public void OnDeserializationComplete() {
		AddMilestoneListener();
	}

	#region Missions
	public void AddMilestoneListener() {
		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;
		Assert.IsNotNull(simGame);

		Statistic milestoneStat = simGame.CompanyStats.GetStatistic(NEXT_STORY_MILESTONE_STAT_NAME);
		milestoneStat ??= simGame.CompanyStats.AddStatistic<int>(NEXT_STORY_MILESTONE_STAT_NAME, 0);
		milestoneStat.AddValueChangeListener(NEXT_STORY_MILESTONE_STAT_NAME, (Statistic stat) => DoChecks());

		Main.Log.LogDebug($"Added value change listener for stat {NEXT_STORY_MILESTONE_STAT_NAME}");
	}

	const string NEXT_STORY_MILESTONE_STAT_NAME = "NextStoryMilestone";
	public bool IsMissionComplete(int targetMilestone) {
		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;
		if (simGame == null)
			return false;

		Statistic stat = simGame.companyStats.GetStatistic("NextStoryMilestone");
		if (stat == null)
			return false;

		int nextStoryMilestone = stat.Value<int>();
		// >, not >=. If they're equal, that means we are allowed to start the mission.
		bool result = nextStoryMilestone > targetMilestone;
		if (result)
			Main.Log.Log($"Next story milestone is {nextStoryMilestone}. Marking milestone {targetMilestone} as complete.");

		return result;
	}

	// Mission 2: Rent to Own
	[LocationHandler(1, 2)]
	public bool CheckMission2() => IsMissionComplete(110);

	// Mission 3: Capture the Argo
	[LocationHandler(3, 4)]
	public bool CheckMission3() => IsMissionComplete(142);

	// Mission 4: Liberation of Weldry
	[LocationHandler(5, 6)]
	public bool CheckMission4() => IsMissionComplete(221);

	// Mission 5: Liberation: Panzyr
	[LocationHandler(7, 8)]
	public bool CheckMission5() => IsMissionComplete(321);

	// Mission 6: Liberation: Smithon
	[LocationHandler(9, 10)]
	public bool CheckMission6() => IsMissionComplete(340);

	// Mission 7: Served Cold
	[LocationHandler(11, 12)]
	public bool CheckMission7() => IsMissionComplete(351);

	// Mission 8: Raising the Dead
	[LocationHandler(13, 14)]
	public bool CheckMission8() => IsMissionComplete(411);

	// Mission 9: Escape
	[LocationHandler(15, 16)]
	public bool CheckMission9() => IsMissionComplete(420);

	// Mission 10: Defense: Smithon
	[LocationHandler(17, 18)]
	public bool CheckMission10() => IsMissionComplete(510);

	// Mission 11: Liberate: Itrom
	[LocationHandler(19, 20)]
	public bool CheckMission11() => IsMissionComplete(530);

	// Mission 12: Defense: Panzyr
	[LocationHandler(21, 22)]
	public bool CheckMission12() => IsMissionComplete(550);

	// Mission 13: Gunboat Diplomacy
	[LocationHandler(23, 24)]
	public bool CheckMission13() => IsMissionComplete(601);

	// Mission 14: Liberate: Tyrlon
	[LocationHandler(25, 26)]
	public bool CheckMission14() => IsMissionComplete(620);

	// Mission 15: Locura
	[LocationHandler(27, 28)]
	public bool CheckMission15() => IsMissionComplete(633);

	// Mission 16: Showdown
	[LocationHandler(29, 30)]
	public bool CheckMission16() => IsMissionComplete(640);
	#endregion

	#region Argo
	public static IReadOnlyDictionary<long, string> argoUpgradesByAPId { get { return _argoUpgradesByAPId; } }
	private static readonly Dictionary<long, string> _argoUpgradesByAPId = new Dictionary<long, string> {
		{ 100, "argoUpgrade_power2" },
		{ 101, "argoUpgrade_power3" },
		{ 102, "argoUpgrade_structure1" },
		{ 103, "argoUpgrade_structure2" },
		{ 104, "argoUpgrade_drive1" },
		{ 105, "argoUpgrade_drive2" },
		{ 106, "argoUpgrade_mechBay2" },
		{ 107, "argoUpgrade_mechBay3" },
		{ 108, "argoUpgrade_mechBay_scaffolding" },
		{ 109, "argoUpgrade_mechBay_refitHarness" },
		{ 110, "argoUpgrade_mechBay_automation1" },
		{ 111, "argoUpgrade_mechBay_automation2" },
		{ 112, "argoUpgrade_mechBay_machineShop" },
		{ 113, "argoUpgrade_pod2" },
		{ 114, "argoUpgrade_pod3" },
		{ 115, "argoUpgrade_medBay2" },
		{ 116, "argoUpgrade_medBay3" },
		{ 117, "argoUpgrade_medBay_hospital" },
		{ 118, "argoUpgrade_rec_lounge1" },
		{ 119, "argoUpgrade_rec_lounge2" },
		{ 120, "argoUpgrade_rec_gym" },
		{ 121, "argoUpgrade_rec_hydroponics" },
		{ 122, "argoUpgrade_rec_library1" },
		{ 123, "argoUpgrade_rec_library2" },
		{ 124, "argoUpgrade_rec_arcade" },
		{ 125, "argoUpgrade_rec_pool" },
		{ 126, "argoUpgrade_trainingModule1" },
		{ 127, "argoUpgrade_trainingModule2" },
		{ 128, "argoUpgrade_trainingModule3" },
	};

	public bool IsArgoResearchComplete(long id) => IsArgoResearchComplete(_argoUpgradesByAPId[id]);
	public bool IsArgoResearchComplete(string upgradeId) {
		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;
		if (simGame == null)
			return false;

		// BattleTech_Data/StreamingAssets/data/shipUpgrades: grep \"Id *
		return simGame.PurchasedArgoUpgrades.Contains(upgradeId);
	}

	[LocationHandler(100)]
	public bool CheckImprovedPowerConduits() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(101)]
	public bool CheckHighCapacityPowerConduits() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(102)]
	public bool CheckStructuralRepair() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(103)]
	public bool CheckStructuralReinforcement() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(104)]
	public bool CheckDriveRepairs() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(105)]
	public bool CheckDriveUpgrades() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(106)]
	public bool CheckMechBay2() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(107)]
	public bool CheckMechBay3() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(108)]
	public bool CheckRepairScaffolding() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(109)]
	public bool CheckRefitHarness() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(110)]
	public bool CheckAutomation() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(111)]
	public bool CheckImprovedAutomation() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(112)]
	public bool CheckMachineShop() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(113)]
	public bool CheckBetaPod() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(114)]
	public bool CheckGammaPod() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(115)]
	public bool CheckMedBay2() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(116)]
	public bool CheckMedBay3() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(117)]
	public bool CheckHospitalBay() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(118)]
	public bool CheckLounge() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(119)]
	public bool CheckUpgradedLounge() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(120)]
	public bool CheckGynmasium() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(121)]
	public bool CheckHydroponicGarden() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(122)]
	public bool CheckLibrary() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(123)]
	public bool CheckImprovedLibrary() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(124)]
	public bool CheckArcade() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(125)]
	public bool CheckLowGPool() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(126)]
	public bool CheckTrainingModule1() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(127)]
	public bool CheckTrainingModule2() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);

	[LocationHandler(128)]
	public bool CheckTrainingModule3() => IsArgoResearchComplete(MethodBase.GetCurrentMethod().GetCustomAttribute<LocationHandlerAttribute>().id1);
	#endregion

	#region Pilot Thresholds
	public bool DoesPilotHaveSkillAtLevel(Pilot pilot, int level, SkillType skill) {
		switch (skill) {
			case SkillType.Piloting:
				return pilot.Piloting >= level;
			case SkillType.Gunnery:
				return pilot.Gunnery >= level;
			case SkillType.Guts:
				return pilot.Guts >= level;
			case SkillType.Tactics:
				return pilot.Tactics >= level;
			default:
				Main.Log.LogError("Invalid SkillType {skill} passed to IsPilotPastThreshold");
				return false;
		}
	}

	public bool DoesAnyPilotHaveSkillAtLevel(int level, SkillType skill) {
		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;
		if (simGame.Commander == null)
			return false;

		if (DoesPilotHaveSkillAtLevel(simGame.Commander, level, skill))
			return true;

		foreach (Pilot pilot in simGame.PilotRoster) {
			if (DoesPilotHaveSkillAtLevel(pilot, level, skill))
				return true;
		}

		return false;
	}

	public bool DoesPilotHaveAllSkillsAtLevel(Pilot pilot, int level) {
		return pilot.Piloting >= level && pilot.Gunnery >= level && pilot.Guts >= level && pilot.Tactics >= level;
	}

	public bool DoesAnyPilotHaveAllSkillsAtLevel(int level) {
		SimGameState simGame = UnityGameInstance.BattleTechGame.Simulation;

		if (simGame.Commander == null)
			return false;

		if (DoesPilotHaveAllSkillsAtLevel(simGame.Commander, level))
			return true;

		foreach (Pilot pilot in simGame.PilotRoster) {
			if (DoesPilotHaveAllSkillsAtLevel(pilot, level))
				return true;
		}

		return false;
	}

	[LocationHandler(200)]
	public bool DoesAnyPilotHave5Gunnery() => DoesAnyPilotHaveSkillAtLevel(5, SkillType.Gunnery);

	[LocationHandler(201)]
	public bool DoesAnyPilotHave5Piloting() => DoesAnyPilotHaveSkillAtLevel(5, SkillType.Piloting);

	[LocationHandler(202)]
	public bool DoesAnyPilotHave5Guts() => DoesAnyPilotHaveSkillAtLevel(5, SkillType.Guts);

	[LocationHandler(203)]
	public bool DoesAnyPilotHave5Tactics() => DoesAnyPilotHaveSkillAtLevel(5, SkillType.Tactics);

	[LocationHandler(204)]
	public bool DoesAnyPilotHave5InAllSkills() => DoesAnyPilotHaveAllSkillsAtLevel(5);

	[LocationHandler(205)]
	public bool DoesAnyPilotHave8Gunnery() => DoesAnyPilotHaveSkillAtLevel(8, SkillType.Gunnery);

	[LocationHandler(206)]
	public bool DoesAnyPilotHave8Piloting() => DoesAnyPilotHaveSkillAtLevel(8, SkillType.Piloting);

	[LocationHandler(207)]
	public bool DoesAnyPilotHave8Guts() => DoesAnyPilotHaveSkillAtLevel(8, SkillType.Guts);

	[LocationHandler(208)]
	public bool DoesAnyPilotHave8Tactics() => DoesAnyPilotHaveSkillAtLevel(8, SkillType.Tactics);

	[LocationHandler(209)]
	public bool DoesAnyPilotHave8InAllSkills() => DoesAnyPilotHaveAllSkillsAtLevel(8);

	[LocationHandler(210)]
	public bool DoesAnyPilotHave10Gunnery() => DoesAnyPilotHaveSkillAtLevel(10, SkillType.Gunnery);

	[LocationHandler(211)]
	public bool DoesAnyPilotHave10Piloting() => DoesAnyPilotHaveSkillAtLevel(10, SkillType.Piloting);

	[LocationHandler(212)]
	public bool DoesAnyPilotHave10Guts() => DoesAnyPilotHaveSkillAtLevel(10, SkillType.Guts);

	[LocationHandler(213)]
	public bool DoesAnyPilotHave10Tactics() => DoesAnyPilotHaveSkillAtLevel(10, SkillType.Tactics);

	[LocationHandler(214)]
	public bool DoesAnyPilotHave10InAllSkills() => DoesAnyPilotHaveAllSkillsAtLevel(10);
	#endregion

	#region Salvage
	public void CompleteSalvageLocationCheck(long id) {
		Assert.IsTrue(SalvageUtils.MIN_SALVAGE_ID <= id && id < SalvageUtils.MIN_SALVAGE_ID + ArchipelagoBridge.instance.GetSalvageLocationCount());
		if (checkedLocations.Add(id))
			ArchipelagoBridge.instance.CompleteLocationCheck(id);
	}

	public long? GetUnclaimedSalvageId() {
		int salvageLocationCount = ArchipelagoBridge.instance.GetSalvageLocationCount();

		List<long> unclaimedSalvageLocations = new List<long>(salvageLocationCount);
		for (int i = 0; i < salvageLocationCount; ++i) {
			long salvageLocation = SalvageUtils.MIN_SALVAGE_ID + i;
			if (!checkedLocations.Contains(salvageLocation))
				unclaimedSalvageLocations.Add(salvageLocation);
		}

		return unclaimedSalvageLocations.Count > 0 ? unclaimedSalvageLocations.GetRandomElement() : null;
	}
	#endregion

	#region Shops
	public void CompleteShopLocationCheck(long id) {
		Assert.IsTrue(ShopUtils.MIN_SHOP_LOCATION_ID <= id && id < ShopUtils.MAX_SHOP_LOCATION_ID);
		if (checkedLocations.Add(id))
			ArchipelagoBridge.instance.CompleteLocationCheck(id);
	}

	public List<long> GetUnclaimedShopLocations(long shopId) {
		Assert.IsTrue(ShopUtils.MIN_SHOP_LOCATION_ID <= shopId && shopId < ShopUtils.MAX_SHOP_LOCATION_ID);

		int shopLocationCount = ArchipelagoBridge.instance.GetDynamicLocationCount(shopId);

		List<long> locations = new List<long>(shopLocationCount);
		for (long i = 0; i < shopLocationCount; ++i) {
			long apId = shopId + i;
			if (!checkedLocations.Contains(apId))
				locations.Add(apId);
		}
		return locations;
	}
	#endregion

	public const long MIN_SECONDARY_OBJECTIVES_LOCATION_ID = 1800;
	public void SecondaryObjectivesCompleted(int count) {
		if (count <= 0)
			return;

		int prevCompletedSecondaryObjectives = _completedSecondaryObjectives;
		int prevCompletedLocationCount = Mathf.Min(_completedSecondaryObjectives / ArchipelagoBridge.instance.GetSecondaryObjectivesPerReward(),
			ArchipelagoBridge.instance.GetSecondaryObjectiveLocationCount());

		_completedSecondaryObjectives += count;

		int completedLocationCount = Mathf.Min(_completedSecondaryObjectives / ArchipelagoBridge.instance.GetSecondaryObjectivesPerReward(),
			ArchipelagoBridge.instance.GetSecondaryObjectiveLocationCount());

		Main.Log.Log($"Went from {prevCompletedSecondaryObjectives} secondary objectives ({prevCompletedLocationCount} locations) to " +
			$"{_completedSecondaryObjectives} secondary objectives ({completedLocationCount} locations)");

		for (int i = 0; i < prevCompletedLocationCount; ++i) {
			long locationId = MIN_SECONDARY_OBJECTIVES_LOCATION_ID + i;
			Assert.IsTrue(checkedLocations.Contains(locationId));
		}

		for (int i = prevCompletedLocationCount; i < completedLocationCount; ++i) {
			long locationId = MIN_SECONDARY_OBJECTIVES_LOCATION_ID + i;
			bool successfullyAddedLocation = checkedLocations.Add(locationId);
			Assert.IsTrue(successfullyAddedLocation);
			ArchipelagoBridge.instance.CompleteLocationCheck(locationId);
		}
	}

	#region Contracts
	public const long MIN_CONTRACT_LOCATION_ID = 1900;
	public const long MAX_CONTRACT_LOCATION_ID = 2999;
	// Individual contract IDs are in SimGameStateContractPatches

	public void ContractCompleted(long apId, int difficulty) {
		Assert.IsTrue(MIN_CONTRACT_LOCATION_ID <= apId && apId <= MAX_CONTRACT_LOCATION_ID);
		Assert.IsTrue(apId % 100 == 0);

		int locationIdCount = ArchipelagoBridge.instance.GetDynamicLocationCount(apId);
		for (int i = 0; i < locationIdCount; ++i) {
			long locationId = apId + i;

			int minDifficulty = ArchipelagoBridge.instance.GetContractDifficulty(locationId);
			if (difficulty < minDifficulty)
				continue;

			int completedContractCount = 0;
			_completedContracts.TryGetValue(locationId, out completedContractCount);
			++completedContractCount;
			_completedContracts[locationId] = completedContractCount;

			int contractCount = ArchipelagoBridge.instance.GetContractCount(locationId);

			Main.Log.Log($"Completed {completedContractCount}/{contractCount} contracts towards location id {locationId} " +
				$"(min difficulty: {minDifficulty})");

			if (completedContractCount >= contractCount && checkedLocations.Add(locationId))
				ArchipelagoBridge.instance.CompleteLocationCheck(locationId);
		}
	}
	#endregion
}
