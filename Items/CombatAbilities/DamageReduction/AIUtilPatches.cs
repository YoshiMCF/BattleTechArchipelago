using BattleTech;
using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class AIUtilPatches {
	[HarmonyPatch(typeof(AIUtil), nameof(AIUtil.ExpectedDamageForAttack))]
	[HarmonyPrefix]
	public static void ExpectedDamageForAttack(AbstractActor unit, AIUtil.AttackType attackType, List<Weapon> weaponList, ICombatant target,
			Vector3 attackPosition, Vector3 targetPosition, bool useRevengeBonus, AbstractActor unitForBVContext) {
		if (target is AbstractActor)
			ArchipelagoBridge.instance.itemsHandler.combatAbilityUtils.PushAbilityTarget((AbstractActor)target);
	}

	// ExpectedDamageForAttack is a whole big thing
	// Rather than rewriting it completely, intercept calls to Combat.Constants.ResolutionConstants.(.*)DamageMultiplier.
	// which is accessed via Combat.ToHit.GetBlowQualityMultiplier.
	// See CombatResolutionConstantsDefPatches.

	[HarmonyPatch(typeof(AIUtil), nameof(AIUtil.ExpectedDamageForAttack))]
	[HarmonyPostfix]
	public static void ExpectedDamageForAttack(AbstractActor unit, AIUtil.AttackType attackType, List<Weapon> weaponList, ICombatant target,
			Vector3 attackPosition, Vector3 targetPosition, bool useRevengeBonus, AbstractActor unitForBVContext, ref float __result) {
		if (target is AbstractActor)
			ArchipelagoBridge.instance.itemsHandler.combatAbilityUtils.PopAbilityTarget((AbstractActor)target);
	}
}
