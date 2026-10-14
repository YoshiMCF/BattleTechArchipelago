using BattleTech;
using HarmonyLib;
using UnityEngine.Assertions;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class StatisticEffectAbilityPatches {
	[HarmonyPatch(typeof(StatisticEffect), nameof(StatisticEffect.OnEffectBegin))]
	[HarmonyPrefix]
	public static bool OnEffectBegin(StatisticEffect __instance, bool skipLogging) {
		// __instance.Target.Team is not yet set, so we can't filter to the local player's units.
		// Defer all effects we care about to OnEffectPhaseBegin.
		return !CombatAbilityUtils.BTAbilityIDsToAPIDs.ContainsKey(__instance.id);
	}

	[HarmonyPatch(typeof(StatisticEffect), nameof(StatisticEffect.OnEffectPhaseBegin))]
	[HarmonyPostfix]
	public static void OnEffectPhaseBegin(StatisticEffect __instance) {
		if (!CombatAbilityUtils.BTAbilityIDsToAPIDs.TryGetValue(__instance.id, out long apId))
			return;

		bool wasEffectDeferred = __instance.historyEventUIDs.Count == 0;
		bool isLocalPlayer = __instance.Target.team.IsLocalPlayer;
		bool hasItem = ArchipelagoBridge.instance.itemsHandler.HasItem(apId);
		if (wasEffectDeferred && (!isLocalPlayer || hasItem)) {
			Main.Log.LogDebug($"\tModifying {__instance.Target.GetPilot()?.Name}.{__instance.id}: {__instance.effectData.statisticData.statName}");
			int historyEventUID = __instance.statCollection.ModifyStatistic(__instance.id, __instance.stackItemUID, __instance.effectData.statisticData.statName,
				__instance.effectData.statisticData.operation, __instance.modVariant);
			__instance.historyEventUIDs.Add(historyEventUID);
		}
	}
}
