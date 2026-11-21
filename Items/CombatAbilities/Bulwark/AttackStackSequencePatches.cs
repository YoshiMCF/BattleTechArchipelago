using BattleTech;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class AttackStackSequencePatches {
	[HarmonyPatch(typeof(AttackStackSequence), nameof(AttackStackSequence.FireSequence))]
	[HarmonyPrefix]
	public static void FireSequencePrefix(AttackStackSequence __instance, AttackDirector.AttackSequence sequence) {
		ArchipelagoBridge.instance.itemsHandler.combatAbilityUtils.abilityTarget = sequence.chosenTarget as AbstractActor;
	}

	// FireSequence is a long sequence of calls to Combat.MessageCenter.PublishMessage.
	// Rather than rewriting it completely, intercept calls to Combat.Constants.ResolutionConstants.(.*)DamageMultiplier.
	// See CombatResolutionConstantsDefPatches.

	[HarmonyPatch(typeof(AttackStackSequence), nameof(AttackStackSequence.FireSequence))]
	[HarmonyPostfix]
	public static void FireSequencePostfix(AttackStackSequence __instance, AttackDirector.AttackSequence sequence) {
		ArchipelagoBridge.instance.itemsHandler.combatAbilityUtils.abilityTarget = null;
	}
}
