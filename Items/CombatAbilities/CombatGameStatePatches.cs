using BattleTech;
using HarmonyLib;
using System.Globalization;
using UnityEngine;
using UnityEngine.Assertions;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class CombatGameStatePatches {

	// TODO move into a class under ItemsHandler so it doesn't survive loading a different game
	private static CombatGameConstants defaultCombatConstants;
	private static int lastProcessedAPItemIndex = -1;
	private static CombatGameConstants apSourceCombatConstants;
	private static CombatGameConstants apTargetCombatConstants;
	private static CombatGameConstants apSourceAndTargetCombatConstants;
	private static bool isBuildingCache;

	private static void CacheAPCombatConstants() {
		CombatGameState combatState = defaultCombatConstants.game.Combat;
		PhaseConstantsDef phase = defaultCombatConstants.Phase;
		SkillConstantsDef skills = defaultCombatConstants.Skills;
		HeatConstantsDef heat = defaultCombatConstants.Heat;

		VisibilityConstantsDef defaultVisibility = defaultCombatConstants.Visibility;
		int apSensorLockImpairedStacks = ArchipelagoBridge.instance.itemsHandler.GetSensorLockImpairedStacks();
		VisibilityConstantsDef apSourceVisibility = defaultCombatConstants.Visibility with {
			NumSensorLockImpairedEffects = apSensorLockImpairedStacks
		};

		ToHitConstantsDef defaultToHit = defaultCombatConstants.ToHit;
		int apSensorLockPipsStripped = ArchipelagoBridge.instance.itemsHandler.GetSensorLockPipsStripped();
		ToHitConstantsDef apSourceToHit = defaultCombatConstants.ToHit with {
			SensorLockPipsStripped = apSensorLockPipsStripped
		};

		int coolantVentHeatReduction = ArchipelagoBridge.instance.itemsHandler.GetCoolantVentHeatReduction();
		EffectData apCoolantVentEffect = EffectData.CreateCopy(defaultCombatConstants.ResolutionConstants.CoolantVentEffect);
		apCoolantVentEffect.Description = new BaseDescriptionDef(defaultCombatConstants.ResolutionConstants.CoolantVentEffect.Description) {
			Details = CombatAbilityUtils.GetCoolantVentEffectAPDetails()
		};
		apCoolantVentEffect.statisticData = defaultCombatConstants.ResolutionConstants.CoolantVentEffect.statisticData.CreateCopy();
		apCoolantVentEffect.statisticData.modValue = coolantVentHeatReduction.ToString(CultureInfo.InvariantCulture);
		CombatResolutionConstantsDef apSourceResolution = defaultCombatConstants.ResolutionConstants with {
			CoolantVentEffect = apCoolantVentEffect
		};

		// abstractActor.GuardLevel == 2, meaning it has two of (Cover, Guarded, Bulwark)
		float apGlancingDamageMultiplier = 1.0f -
			Constants.COVER_OR_GUARDED_DAMAGE_REDUCTION -
			ArchipelagoBridge.instance.itemsHandler.GetBulwarkDamageReduction();
		// abstractActor.GuardLevel == 3, meaning it has all of (Cover, Guarded, Bulwark)
		float apIneffectiveDamageMultiplier = 1.0f -
			(Constants.COVER_OR_GUARDED_DAMAGE_REDUCTION * 2.0f) -
			ArchipelagoBridge.instance.itemsHandler.GetBulwarkDamageReduction();
		CombatResolutionConstantsDef apTargetResolution = defaultCombatConstants.ResolutionConstants with {
			GlancingBlowDamageMultiplier = apGlancingDamageMultiplier,
			IneffectiveBlowDamageMultiplier = apIneffectiveDamageMultiplier,
		};

		CombatValueMultipliersDef valueMult = defaultCombatConstants.CombatValueMultipliers;
		HitTableConstantsDef hitTables = defaultCombatConstants.HitTables;
		PilotingConstantsDef piloting = defaultCombatConstants.PilotingConstants;
		MoraleConstantsDef morale = defaultCombatConstants.MoraleConstants;
		MoraleConstantsDef fury = defaultCombatConstants.FuryConstants;

		CombatUIConstantsDef defaultUI = defaultCombatConstants.CombatUIConstants;
		// Shown when hovering the Brace action
		// Technically a bug in the base game because this doesn't factor in cover.
		int apTargetGuardedDRPercent = Mathf.RoundToInt((1.0f - apGlancingDamageMultiplier) * 100.0f);
		BaseDescriptionDef doneDescriptionBulwark = new BaseDescriptionDef(defaultCombatConstants.CombatUIConstants.DoneDescriptionBulwark) {
			Details = $"Remove UNSTEADY and end this 'Mech's turn. Gain GUARDED ({apTargetGuardedDRPercent}% damage reduction against ranged " +
				$"attacks to the front and side) and ENTRENCHED (50% stability damage reduction)."
		};
		CombatUIConstantsDef apTargetUI = defaultCombatConstants.CombatUIConstants with {
			DoneDescriptionBulwark = doneDescriptionBulwark
		};

		CombatCameraConstantsDef camera = defaultCombatConstants.CameraConstants;
		VFXNamesDef vfx = defaultCombatConstants.VFXNames;
		MovementConstants movement = defaultCombatConstants.MoveConstants;
		DynamicAIRoleConstants ai = defaultCombatConstants.DynamicAIRoleConstants;

		apSourceCombatConstants = new CombatGameConstants(combatState, phase, skills, heat, apSourceVisibility, apSourceToHit,
			apSourceResolution, valueMult, hitTables, piloting, morale, fury, defaultUI, camera, vfx, movement, ai);
		apTargetCombatConstants = new CombatGameConstants(combatState, phase, skills, heat, defaultVisibility, defaultToHit,
			apTargetResolution, valueMult, hitTables, piloting, morale, fury, apTargetUI, camera, vfx, movement, ai);
		apSourceAndTargetCombatConstants = new CombatGameConstants(combatState, phase, skills, heat, apSourceVisibility, apSourceToHit,
			// Use apTargetResolution. No change in apSourceResolution is valid when a target is present.
			apTargetResolution, valueMult, hitTables, piloting, morale, fury, apTargetUI, camera, vfx, movement, ai);
	}

	[HarmonyPatch(typeof(CombatGameState), nameof(CombatGameState.Constants), MethodType.Getter)]
	[HarmonyPostfix]
	public static void GetConstants(CombatGameState __instance, ref CombatGameConstants __result) {
		// CombatGameConstants' constructor calls BuildClusterTables -> HitLocation.GetMechHitTable -> CombatGameState.Constants (this function)
		// If we're in that recursion, return defaults.
		if (isBuildingCache)
			return;

		if (defaultCombatConstants == null)
			defaultCombatConstants = __result;
		if (lastProcessedAPItemIndex != ArchipelagoBridge.instance.itemsHandler.GetLastProcessedItemIndex()) {
			isBuildingCache = true;
			CacheAPCombatConstants();
			lastProcessedAPItemIndex = ArchipelagoBridge.instance.itemsHandler.GetLastProcessedItemIndex();
			isBuildingCache = false;
		}

		AbstractActor source = ArchipelagoBridge.instance.itemsHandler.combatAbilityUtils.abilitySource;
		AbstractActor target = ArchipelagoBridge.instance.itemsHandler.combatAbilityUtils.abilityTarget;

		bool useAPSourceConstants = source != null && source.team.IsLocalPlayer;
		bool useAPTargetConstants = target != null && target.team.IsLocalPlayer;

		if (useAPSourceConstants && useAPTargetConstants)
			__result = apSourceAndTargetCombatConstants; // Mortar shooting yourself TODO test
		else if (useAPSourceConstants)
			__result = apSourceCombatConstants;
		else if (useAPTargetConstants)
			__result = apTargetCombatConstants;
		else
			__result = defaultCombatConstants;
	}
}
