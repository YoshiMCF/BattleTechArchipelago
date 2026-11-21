using BattleTech;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class ActiveProbeSequencePatches {
	[HarmonyPatch(typeof(ActiveProbeSequence), nameof(ActiveProbeSequence.FireWave))]
	[HarmonyPrefix]
	public static void FireWavePrefix(ActiveProbeSequence __instance) {
		ArchipelagoBridge.instance.itemsHandler.combatAbilityUtils.PushAbilitySource(__instance.owningActor);
	}

	// FireWave is a whole long thing.
	// Rather than rewriting it completely, intercept calls to Combat.Constants.Visibility.NumSensorLockImpairedEffects
	// and Combat.Constants.ToHit.SensorLockPipsStripped (via StripEvasivePips()).
	// See SensorLockResolutionContantsDefPatches.

	[HarmonyPatch(typeof(ActiveProbeSequence), nameof(ActiveProbeSequence.FireWave))]
	[HarmonyPostfix]
	public static void FireWavePostfix(ActiveProbeSequence __instance) {
		ArchipelagoBridge.instance.itemsHandler.combatAbilityUtils.PopAbilitySource(__instance.owningActor);
	}
}
