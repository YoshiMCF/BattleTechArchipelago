using BattleTech;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class AttackSequencePatches {
	[HarmonyPatch(typeof(AttackDirector.AttackSequence), nameof(AttackDirector.AttackSequence.OnAttackSequenceImpact))]
	[HarmonyPrefix]
	public static void OnAttackSequenceImpactPrefix(AttackDirector.AttackSequence __instance, MessageCenterMessage message) {
		if (__instance.chosenTarget is AbstractActor)
			ArchipelagoBridge.instance.itemsHandler.combatAbilityUtils.PushAbilityTarget((AbstractActor)__instance.chosenTarget);
	}

	// OnAttackSequenceImpact is a whole big thing
	// Rather than rewriting it completely, intercept calls to Combat.Constants.ResolutionConstants.(.*)DamageMultiplier.
	// which is accessed via Director.Combat.ToHit.GetBlowQualityMultiplier.
	// See CombatResolutionConstantsDefPatches.

	[HarmonyPatch(typeof(AttackDirector.AttackSequence), nameof(AttackDirector.AttackSequence.OnAttackSequenceImpact))]
	[HarmonyPostfix]
	public static void OnAttackSequenceImpactPostfix(AttackDirector.AttackSequence __instance, MessageCenterMessage message) {
		if (__instance.chosenTarget is AbstractActor)
			ArchipelagoBridge.instance.itemsHandler.combatAbilityUtils.PopAbilityTarget((AbstractActor)__instance.chosenTarget);
	}
}
