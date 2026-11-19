using BattleTech;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Assertions;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class SensorLockCombatGameStatePatches {
	// Can't patch VisibilityConstantsDef.NumSensorLockImpairedEffects and ToHitConstantsDef.SensorLockPipsStripped directly -
	// they're fields, not properties
	public static AbstractActor source {
		get;
		set {
			if (value != null)
				Assert.IsNull(field);

			field = value;
		}
	} = null;

	// In addition to SensorLockSequence and ActiveProbeSequence, AIUtil also references SensorLockPipsStripped.
	// But the AI only cares about how many pips it can strip, and that's always the default.

	[HarmonyPatch(typeof(CombatGameState), nameof(CombatGameState.Constants), MethodType.Getter)]
	[HarmonyPostfix]
	public static void GetConstants(CombatGameState __instance, ref CombatGameConstants __result) {
		bool useDefaults = source == null || !source.team.IsLocalPlayer;

		__result.Visibility = __result.Visibility with {
			NumSensorLockImpairedEffects = useDefaults ? Constants.DEFAULT_SENSOR_LOCK_IMPAIRED_STACKS :
				ArchipelagoBridge.instance.itemsHandler.GetSensorLockImpairedStacks()
		};

		__result.ToHit = __result.ToHit with {
			SensorLockPipsStripped = useDefaults ? Constants.DEFAULT_SENSOR_LOCK_PIPS_STRIPPED :
				ArchipelagoBridge.instance.itemsHandler.GetSensorLockPipsStripped()
		};
	}
}
