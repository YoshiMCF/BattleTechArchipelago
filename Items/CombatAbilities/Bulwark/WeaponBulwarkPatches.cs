using BattleTech;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class WeaponBulwarkPatches {
	[HarmonyPatch(typeof(Weapon), nameof(Weapon.DamagePerShotPredicted))]
	[HarmonyPrefix]
	public static void DamagePerShotPredictedPrefix(Weapon __instance, DesignMaskDef designMask, AttackImpactQuality blowQuality, ICombatant target,
			LineOfFireLevel lofLevel) {
		ArchipelagoBridge.instance.itemsHandler.combatAbilityUtils.abilityTarget = target as AbstractActor;
	}

	// Following the pattern in AttackStackSequencePatches here:
	// Rather than rewriting DamagePerShotPredicted completely, interecept calls to Combat.Constants.ResolutionConstants.(.*)DamageMultiplier
	// which is accessed via Combat.ToHit.GetBlowQualityMultiplier.
	// See CombatResolutionConstantsDefPatches.

	[HarmonyPatch(typeof(Weapon), nameof(Weapon.DamagePerShotPredicted))]
	[HarmonyPostfix]
	public static void DamagePerShotPredictedPostfix(Weapon __instance, DesignMaskDef designMask, AttackImpactQuality blowQuality, ICombatant target,
			LineOfFireLevel lofLevel, ref float __result) {
		ArchipelagoBridge.instance.itemsHandler.combatAbilityUtils.abilityTarget = null;
	}
}
