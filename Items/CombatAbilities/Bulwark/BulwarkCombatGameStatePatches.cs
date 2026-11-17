using BattleTech;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Assertions;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class BulwarkCombatGameStatePatches {
	// Can't patch CombatResolutionConstants.GlancingBlowDamageMultiplier and IneffectiveBlowDamageMultiplier directly -
	// they're fields, not properties
	public static AbstractActor target {
		get;
		set {
			if (value != null)
				Assert.IsNull(field);

			field = value;
		}
	} = null;

	[HarmonyPatch(typeof(CombatGameState), nameof(CombatGameState.Constants), MethodType.Getter)]
	[HarmonyPostfix]
	public static void GetConstants(CombatGameState __instance, ref CombatGameConstants __result) {
		bool useDefaults = target == null || !target.team.IsLocalPlayer || !target.HasBulwarkAbility;
		// abstractActor.GuardLevel == 2, meaning it has two of (Cover, Guarded, Bulwark)
		float glancingDamageMultiplier = useDefaults ? Constants.DEFAULT_GLANCING_DAMAGE_MULTIPLIER :
			1.0f - Constants.COVER_OR_GUARDED_DAMAGE_REDUCTION - ArchipelagoBridge.instance.itemsHandler.GetBulwarkDamageReduction();
		// abstractActor.GuardLevel == 3, meaning it has all of (Cover, Guarded, Bulwark)
		float ineffectiveDamageMultiplier = useDefaults ? Constants.DEFAULT_INEFFECTIVE_DAMAGE_MULTIPLIER :
			1.0f - (Constants.COVER_OR_GUARDED_DAMAGE_REDUCTION * 2.0f) - ArchipelagoBridge.instance.itemsHandler.GetBulwarkDamageReduction();

		__result.ResolutionConstants = __result.ResolutionConstants with {
			GlancingBlowDamageMultiplier = glancingDamageMultiplier,
			IneffectiveBlowDamageMultiplier = ineffectiveDamageMultiplier,
		};

		// Shown when hovering the Brace action
		// Technically a bug in the base game because this doesn't factor in cover.
		int guardedDRPercent = Mathf.RoundToInt((1.0f - glancingDamageMultiplier) * 100.0f);
		string doneDescriptionBulwark = $"Remove UNSTEADY and end this 'Mech's turn. Gain GUARDED ({guardedDRPercent}% damage reduction against " +
			$"ranged attacks to the front and side) and ENTRENCHED (50% stability damage reduction).";

		__result.CombatUIConstants.DoneDescriptionBulwark.Details = doneDescriptionBulwark;
	}
}
