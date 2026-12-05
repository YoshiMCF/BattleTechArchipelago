using BattleTech;
using BattleTech.Framework;
using HarmonyLib;
using System.Collections.Generic;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class SimGameStateContractPatches {

	// Contract type values are from BattleTech_DAta/StreamingAssets/data/enums/ContractType.json
	private static IReadOnlyDictionary<int, long> ContractTypeToAPID = new Dictionary<int, long> {
		{ 15, 1900 }, // Ambush Convoy
		{ 10, 2000 }, // Assassinate
		{ 7, 2100 }, // Capture Base
		{ 8, 2200 }, // Capture Escort
		{ 11, 2300 }, // Defend Base
		{ 6, 2400 }, // Destroy Base
		{ 9, 2500 }, // Rescue
		{ 3, 2600 }, // Simple Battle
		{ 52, 2700 }, // Three Way Battle
		{ 50, 2800 }, // Fire Mission
		{ 53, 2900 } // Attack Defend
	};

	[HarmonyPatch(typeof(SimGameState), nameof(SimGameState.OnCompleteContract))]
	[HarmonyPostfix]
	public static void OnCompleteContract(SimGameState __instance, Contract contract) {
		Main.Log.Log($"Completed contract {contract.Name}, type: {contract.ContractTypeValue.ID} {contract.ContractTypeValue.Name}, " +
			$"difficulty: {contract.Difficulty}, result: {contract.TheMissionResult}");

		if (contract.TheMissionResult != MissionResult.Victory)
			return;
		if (!ContractTypeToAPID.TryGetValue(contract.ContractTypeValue.ID, out long apId))
			return;

		ArchipelagoBridge.instance.locationsHandler.ContractCompleted(apId, contract.Difficulty);
	}
}
