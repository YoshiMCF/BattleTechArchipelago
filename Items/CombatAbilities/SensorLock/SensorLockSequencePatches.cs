using BattleTech;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class SensorLockSequencePatches {
	[HarmonyPatch(typeof(SensorLockSequence), nameof(SensorLockSequence.FireWave))]
	[HarmonyPrefix]
	public static void FireWavePrefix(SensorLockSequence __instance) {
		ArchipelagoBridge.instance.itemsHandler.combatAbilityUtils.PushAbilitySource(__instance.owningActor);
	}

	// FireWave is a whole long thing.
	// Rather than rewriting it completely, intercept calls to Combat.Constants.Visibility.NumSensorLockImpairedEffects
	// and Combat.Constants.ToHit.SensorLockPipsStripped (via StripEvasivePips()).
	// See SensorLockResolutionContantsDefPatches.

	[HarmonyPatch(typeof(SensorLockSequence), nameof(SensorLockSequence.FireWave))]
	[HarmonyPostfix]
	public static void FireWavePostfix(SensorLockSequence __instance) {
		ArchipelagoBridge.instance.itemsHandler.combatAbilityUtils.PopAbilitySource(__instance.owningActor);
	}
}
