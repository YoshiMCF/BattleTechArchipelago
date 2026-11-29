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

		// The default implementation assumes cover, guarded, and bulwark are all interchangeable.
		// Replace them with NaN here so that if those values actually get used anywhere, it's obviously wrong or triggers an exception.
		CombatResolutionConstantsDef apTargetResolution = defaultCombatConstants.ResolutionConstants with {
			GlancingBlowDamageMultiplier = float.NaN,
			IneffectiveBlowDamageMultiplier = float.NaN,
			NormalBlowDamageMultiplier = float.NaN
		};

		CombatValueMultipliersDef valueMult = defaultCombatConstants.CombatValueMultipliers;
		HitTableConstantsDef hitTables = defaultCombatConstants.HitTables;
		PilotingConstantsDef piloting = defaultCombatConstants.PilotingConstants;
		MoraleConstantsDef morale = defaultCombatConstants.MoraleConstants;
		MoraleConstantsDef fury = defaultCombatConstants.FuryConstants;
		CombatUIConstantsDef ui = defaultCombatConstants.CombatUIConstants;
		CombatCameraConstantsDef camera = defaultCombatConstants.CameraConstants;
		VFXNamesDef vfx = defaultCombatConstants.VFXNames;
		MovementConstants movement = defaultCombatConstants.MoveConstants;
		DynamicAIRoleConstants ai = defaultCombatConstants.DynamicAIRoleConstants;

		apSourceCombatConstants = new CombatGameConstants(combatState, phase, skills, heat, apSourceVisibility, apSourceToHit,
			apSourceResolution, valueMult, hitTables, piloting, morale, fury, ui, camera, vfx, movement, ai);
		apTargetCombatConstants = new CombatGameConstants(combatState, phase, skills, heat, defaultVisibility, defaultToHit,
			apTargetResolution, valueMult, hitTables, piloting, morale, fury, ui, camera, vfx, movement, ai);
		apSourceAndTargetCombatConstants = new CombatGameConstants(combatState, phase, skills, heat, apSourceVisibility, apSourceToHit,
			// Use apTargetResolution. No change in apSourceResolution is valid when a target is present.
			apTargetResolution, valueMult, hitTables, piloting, morale, fury, ui, camera, vfx, movement, ai);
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
