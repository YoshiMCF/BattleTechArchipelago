using BattleTech;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class ToHitPatches {
	/* This function is referenced from:
	 * Weapon.DamagePerShotPredicted
	 * AttackDirector.OnAttackSequenceImpact
	 * AIUtil.ExpectedDamageForAttack */
	[HarmonyPatch(typeof(ToHit), nameof(ToHit.GetBlowQualityMultiplier))]
	[HarmonyPrefix]
	public static bool GetBlowQualityMultiplier(ToHit __instance, AttackImpactQuality quality, ref float __result) {
		if (quality == AttackImpactQuality.Solid) { // No cover, guarded, or bulwark, including back shots and Breaching Shot
			__result = 1.0f;
			return false;
		}

		ItemsHandler itemsHandler = ArchipelagoBridge.instance.itemsHandler;

		// All of the functions mentioned above will have set an abilityTarget that we can use here to determine damage reduction
		AbstractActor target = itemsHandler.combatAbilityUtils.abilityTarget;
		if (target == null || !target.team.IsLocalPlayer)
			return true;

		__result = 1.0f;
		if (target.HasCover)
			__result -= itemsHandler.GetCoverDamageReduction();
		if (target.BracedLastRound && !target.GuardedWasBroken)
			__result -= itemsHandler.GetGuardedDamageReduction();
		if (target.HasBulwarkAbility)
			__result -= itemsHandler.GetBulwarkDamageReduction();

		return false;
	}
}
