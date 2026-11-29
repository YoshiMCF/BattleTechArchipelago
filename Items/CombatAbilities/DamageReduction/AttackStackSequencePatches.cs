using BattleTech;
using HarmonyLib;
using Localize;
using UnityEngine;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class AttackStackSequencePatches {
	[HarmonyPatch(typeof(AttackStackSequence), nameof(AttackStackSequence.FireSequence))]
	[HarmonyPrefix]
	public static bool FireSequencePrefix(AttackStackSequence __instance, AttackDirector.AttackSequence sequence) {
		AbstractActor abstractActor = sequence.chosenTarget as AbstractActor;
		if (abstractActor == null || !abstractActor.team.IsLocalPlayer)
			return true;

		__instance.Combat.EffectManager.CreateEffect(__instance.Combat.Constants.Visibility.FiredWeaponsEffect, sequence.id.ToString(),
				sequence.stackItemUID, __instance.owningActor, __instance.owningActor, default(WeaponHitInfo), attackIndex: -1);
		__instance.owningActor.UpdateVisibilityCache(__instance.Combat.GetAllCombatants());
		__instance.Combat.AttackDirector.PerformAttack(sequence);
		bool isFuryInspired = __instance.owningActor.IsFuryInspired;
		bool isBreachingShot = sequence.IsBreachingShot;
		bool isBackAttack = abstractActor != null &&
				__instance.Combat.HitLocation.GetAttackDirection(__instance.owningActor, abstractActor) == AttackDirection.FromBack;

		if (isFuryInspired || isBreachingShot || isBackAttack || sequence.isMelee) {
			if (abstractActor.IsEvasive && isFuryInspired)
				__instance.Combat.MessageCenter.PublishMessage(new AddSequenceToStackMessage(
					new ShowActorInfoSequence(__instance.owningActor, "IGNORES EVASIVE", FloatieMessage.MessageNature.Buff, false)));

			if (abstractActor.GuardLevel > 0) {
				if (sequence.meleeAttackType == MeleeAttackType.DFA)
					__instance.Combat.MessageCenter.PublishMessage(new AddSequenceToStackMessage(
						new ShowActorInfoSequence(abstractActor, "DFA ATTACK", FloatieMessage.MessageNature.Debuff, false)));
				else if (sequence.isMelee)
					__instance.Combat.MessageCenter.PublishMessage(new AddSequenceToStackMessage(
						new ShowActorInfoSequence(abstractActor, "MELEE ATTACK", FloatieMessage.MessageNature.Debuff, false)));
				else if (isBackAttack)
					__instance.Combat.MessageCenter.PublishMessage(new AddSequenceToStackMessage(
						new ShowActorInfoSequence(abstractActor, "REAR ATTACK", FloatieMessage.MessageNature.Debuff, false)));
				else
					__instance.Combat.MessageCenter.PublishMessage(new AddSequenceToStackMessage(
						new ShowActorInfoSequence(abstractActor, "BREACHING SHOT", FloatieMessage.MessageNature.Debuff, false)));

				if (abstractActor.HasCover)
					__instance.Combat.MessageCenter.PublishMessage(new AddSequenceToStackMessage(
						new ShowActorInfoSequence(abstractActor, "IGNORES COVER", FloatieMessage.MessageNature.Debuff, false)));
				if (abstractActor.BracedLastRound)
					__instance.Combat.MessageCenter.PublishMessage(new AddSequenceToStackMessage(
						new ShowActorInfoSequence(abstractActor, "IGNORES GUARDED", FloatieMessage.MessageNature.Debuff, false)));
			}

		} else if (sequence.attackTotalShotsHit > 0) {
			// Significant changes to default implementation start here.
			// Default implementation does a switch on abstractActor.GuardLevel and figures out in more of a hardcoded way
			// which modifiers are active, then looks up damage reduction in Combat.Constants.ResolutionConstants.

			System.Text.StringBuilder defenseStr = new System.Text.StringBuilder();
			int totalDamageReduction = 0;

			if (abstractActor.HasCover) {
				defenseStr.Append("COVER");
				totalDamageReduction += Mathf.RoundToInt(100.0f * ArchipelagoBridge.instance.itemsHandler.GetCoverDamageReduction());
			}

			bool hasGuarded = abstractActor.BracedLastRound && !abstractActor.GuardedWasBroken;
			if (abstractActor.HasCover && hasGuarded)
				defenseStr.Append(" + ");

			if (hasGuarded) {
				defenseStr.Append("GUARDED");
				totalDamageReduction += Mathf.RoundToInt(100.0f * ArchipelagoBridge.instance.itemsHandler.GetGuardedDamageReduction());
			}

			if ((abstractActor.HasCover || hasGuarded) && abstractActor.HasBulwarkAbility) {
				defenseStr.Append(" (BULWARK)");
				totalDamageReduction += Mathf.RoundToInt(100.0f * ArchipelagoBridge.instance.itemsHandler.GetBulwarkDamageReduction());
			}

			if (totalDamageReduction > 0) {
				__instance.Combat.MessageCenter.PublishMessage(new AddSequenceToStackMessage(
					new ShowActorInfoSequence(abstractActor, defenseStr.ToString(), FloatieMessage.MessageNature.Buff, useCamera: false)));

				__instance.Combat.MessageCenter.PublishMessage(new AddSequenceToStackMessage(
					new ShowActorInfoSequence(abstractActor, Strings.T("{0}% DAMAGE REDUCTION", [totalDamageReduction]),
					FloatieMessage.MessageNature.Buff, useCamera: false)));
			}
		}

		return false;
	}
}
