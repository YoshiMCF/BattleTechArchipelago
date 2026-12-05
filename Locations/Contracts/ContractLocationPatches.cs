using BattleTech;
using HarmonyLib;
using System.Collections.Generic;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class ContractLocationPatches {
	[HarmonyPatch(typeof(Contract), nameof(Contract.ShortDescription), MethodType.Getter)]
	[HarmonyPostfix]
	public static void GetShortDescription(Contract __instance, ref string __result) {
		if (!ContractUtils.ContractTypeToAPID.TryGetValue(__instance.ContractTypeValue.ID, out long apId))
			return;

		List<string> descriptionAdditions = new List<string>();

		int locationIdCount = ArchipelagoBridge.instance.GetDynamicLocationCount(apId);
		for (int i = 0; i < locationIdCount; ++i) {
			long locationId = apId + i;

			int minDifficulty = ArchipelagoBridge.instance.GetContractDifficulty(locationId);
			if (__instance.Difficulty < minDifficulty)
				continue;

			int completedContractCount = 0;
			ArchipelagoBridge.instance.locationsHandler.completedContracts.TryGetValue(locationId, out completedContractCount);

			int contractCountForReward = ArchipelagoBridge.instance.GetContractCount(locationId);
			if (completedContractCount < contractCountForReward) {
				string uiDifficulty;
				if (minDifficulty == 1)
					uiDifficulty = "½";
				else
					uiDifficulty = (minDifficulty / 2).ToString() + ((minDifficulty % 2 == 0) ? "" : "½");

				int additionalContractsForReward = contractCountForReward - completedContractCount;
				string contractStr = additionalContractsForReward == 1 ? "contract" : "contracts";

				descriptionAdditions.Add($"Complete {additionalContractsForReward} more {__instance.contractTypeValue.FriendlyName} {contractStr} " +
					$"at difficulty {uiDifficulty}+ for an Archipelago reward.");
			}
		}

		if (descriptionAdditions.Count > 0) {
			System.Text.StringBuilder str = new System.Text.StringBuilder();
			str.Append("<b><color=yellow>");
			foreach (string addition in descriptionAdditions)
				str.AppendLine(addition);
			str.AppendLine("</color></b>");
			str.Append(__result);

			__result = str.ToString();
		}
	}
}
