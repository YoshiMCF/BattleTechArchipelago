using Archipelago.Newtonsoft.Json;
using BattleTech;
using HarmonyLib;
using HBS.Collections;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Assertions;

namespace BattleTechArchipelago;

[HarmonyPatch]
[JsonObject(MemberSerialization.OptIn)]
public class LocationsHandler : MonoBehaviour {

	// int locationId -> function that returns true if the check has succeeded
	// Populated automatically using the [LocationHandler(id)] attribute
	protected static readonly IReadOnlyDictionary<long, Func<LocationsHandler, bool>> _locationHandlers;

	// Locations that have passed and no longer need to be checked again
	[JsonProperty]
	protected HashSet<long> _passedLocations = new HashSet<long>();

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
		foreach (KeyValuePair<long, Func<LocationsHandler, bool>> kvp in _locationHandlers) {
			if (_passedLocations.Contains(kvp.Key))
				continue;

			if (kvp.Value(this)) {
				ArchipelagoBridge.instance.CompleteLocationCheck(kvp.Key);
				_passedLocations.Add(kvp.Key);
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
}
