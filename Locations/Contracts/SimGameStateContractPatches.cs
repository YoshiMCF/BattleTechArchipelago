using BattleTech;
using HarmonyLib;
using System.Collections.Generic;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class SimGameStateContractPatches {
	[HarmonyPatch(typeof(SimGameState), nameof(SimGameState.OnCompleteContract))]
	[HarmonyPostfix]
	public static void OnCompleteContract(SimGameState __instance, Contract contract) {
		int secondaryObjectivesCompleted = 0;
		foreach (MissionObjectiveResult objective in contract.MissionObjectiveResultList) {
			Main.Log.LogDebug($"Objective: {objective.title}  status: {objective.status} isPrimary: {objective.isPrimary}");
			if (objective.status == BattleTech.Framework.ObjectiveStatus.Succeeded && !objective.isPrimary)
				++secondaryObjectivesCompleted;
		}

		Main.Log.Log($"Completed contract {contract.Name}, type: {contract.ContractTypeValue.ID} {contract.ContractTypeValue.Name}, " +
			$"difficulty: {contract.Difficulty}, result: {contract.TheMissionResult}, secondaries completed: {secondaryObjectivesCompleted}");

		ArchipelagoBridge.instance.locationsHandler.SecondaryObjectivesCompleted(secondaryObjectivesCompleted);

		if (contract.TheMissionResult != MissionResult.Victory)
			return;
		if (!ContractUtils.ContractTypeToAPID.TryGetValue(contract.ContractTypeValue.ID, out long apId))
			return;

		ArchipelagoBridge.instance.locationsHandler.ContractCompleted(apId, contract.Difficulty);
	}
}
