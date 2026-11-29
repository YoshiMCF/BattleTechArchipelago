//#define STORE_STACK_TRACES // This kills the framerate during AI turns

using BattleTech;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions;

namespace BattleTechArchipelago;

public class CombatAbilityUtils {
	public static IReadOnlyDictionary<string, long> BTAbilityIDsToAPIDs = new Dictionary<string, long> {
		{ "AbilityDefG5", ItemsHandler.MULTI_TARGET_ITEM_ID },
		{ "AbilityDefG8", ItemsHandler.BREACHING_SHOT_ITEM_ID },
		{ "AbilityDefGu5", ItemsHandler.BULWARK_ITEM_ID },
		{ "AbilityDefGu8", ItemsHandler.COOLANT_VENT_ITEM_ID },
		{ "AbilityDefP5", ItemsHandler.SURE_FOOTING_ITEM_ID },
		{ "AbilityDefP8", ItemsHandler.ACE_PILOT_ITEM_ID },
		{ "AbilityDefT5A", ItemsHandler.SENSOR_LOCK_ITEM_ID },
		{ "AbilityDefT8A", ItemsHandler.MASTER_TACTICIAN_ITEM_ID }
	};

	public static string AbilityLockedName(string AbilityName) => $"{AbilityName} LOCKED";

	public static string AbilityLockedDescription() => "Find this ability to unlock it.";

	private static readonly string BULWARK_DETAILS = "PASSIVE: COVER state provides {0}% damage reduction rather than {1}% damage reduction. " +
		"GUARDED state provides {2}% damage reduction rather than {3}% damage reduction. " +
		"COVER and GUARDED together provide {4}% damage reduction.";
	public static string GetBulwarkAPDetails() {
		float coverDR = ArchipelagoBridge.instance.itemsHandler.GetCoverDamageReduction();
		int coverDRPercent = Mathf.RoundToInt(coverDR * 100.0f);
		float guardedDR = ArchipelagoBridge.instance.itemsHandler.GetGuardedDamageReduction();
		int guardedDRPercent = Mathf.RoundToInt(guardedDR * 100.0f);
		float bulwarkDR = ArchipelagoBridge.instance.itemsHandler.GetBulwarkDamageReduction();
		int bulwarkDRPercent = Mathf.RoundToInt(bulwarkDR * 100.0f);

		return string.Format(BULWARK_DETAILS,
			coverDRPercent + bulwarkDRPercent, coverDRPercent,
			guardedDRPercent + bulwarkDRPercent, guardedDRPercent,
			coverDRPercent + guardedDRPercent + bulwarkDRPercent);
	}

	private static readonly string SENSOR_LOCK_DETAILS = "ACTION: Select a target within sensor range to reveal it until the end of the current " +
		"round and remove {0} of its EVASIVE charges. The target also gains +{1} SENSORS IMPAIRED effect.";
	public static string GetSensorLockAPDetails() {
		ItemsHandler itemsHandler = ArchipelagoBridge.instance.itemsHandler;
		int pipsStripped = itemsHandler.GetSensorLockPipsStripped();
		int impairedStacks = itemsHandler.GetSensorLockImpairedStacks();
		return string.Format(SENSOR_LOCK_DETAILS, pipsStripped, impairedStacks);
	}

	private static readonly string COOLANT_VENT_EFFECT_DETAILS = "Remove {0} extra heat.";
	public static string GetCoolantVentEffectAPDetails() {
		int heatRemoved = ArchipelagoBridge.instance.itemsHandler.GetCoolantVentHeatReduction();
		return string.Format(COOLANT_VENT_EFFECT_DETAILS, heatRemoved);
	}

	private static readonly string COOLANT_VENT_ABILITY_DETAILS = "ACTION: This unit will remove {0} extra heat this round. For the next three " +
		"rounds, this unit will gain an extra 8 heat. There is a 4 round cooldown.";
	public static string GetCoolantVentAbilityAPDetails() {
		int heatRemoved = ArchipelagoBridge.instance.itemsHandler.GetCoolantVentHeatReduction();
		return string.Format(COOLANT_VENT_ABILITY_DETAILS, heatRemoved);
	}

	// Can't patch certain constants such as CombatGameConstants.CombatResolutionConstants.GlancingBlowDamageMultipler directly
	// because they're fields, not properties.
	// Keep track of an ability's source and/or target while CombatGameConstants are accessed to determine if we need to override any constants.
	// The AI's DamagePerShotPredicted can try out multiple different things, so we need to keep a stack of sources and targets.

	private readonly record struct ActorAndStackTrace(AbstractActor actor, System.Diagnostics.StackTrace stack);
	private System.Diagnostics.StackTrace GetStackTrace() {
#if STORE_STACK_TRACES
		return new System.Diagnostics.StackTrace(skipFrames: 1);
#else
		return null;
#endif
	}
	private Stack<ActorAndStackTrace> _abilitySources = new Stack<ActorAndStackTrace>();

	public void PushAbilitySource(AbstractActor actor) {
		Assert.IsNotNull(actor, $"Cannot push null source actor\n{GetStackTrace()}");
		_abilitySources.Push(new ActorAndStackTrace(actor, GetStackTrace()));
	}

	public void PopAbilitySource(AbstractActor actor) {
		Assert.IsNotNull(actor, $"Cannont pop null source actor\n{GetStackTrace()}");
		ActorAndStackTrace popped = _abilitySources.Pop();
		Assert.AreEqual(popped.actor, actor, $"Pop source mismatch. Stack has {popped.actor.DisplayName}, popping {actor.DisplayName}\n" +
			$"Pushed from {popped.stack}\nPopped from {GetStackTrace()}");
	}

	public AbstractActor abilitySource {
		get {
			return _abilitySources.TryPeek(out ActorAndStackTrace result) ? result.actor : null;
		}
	}

	private Stack<ActorAndStackTrace> _abilityTargets = new Stack<ActorAndStackTrace>();

	public void PushAbilityTarget(AbstractActor actor) {
		Assert.IsNotNull(actor, $"Cannot push null target actor\n{GetStackTrace()}");
		_abilityTargets.Push(new ActorAndStackTrace(actor, GetStackTrace()));
	}

	public void PopAbilityTarget(AbstractActor actor) {
		Assert.IsNotNull(actor, $"Cannont pop null target actor\n{GetStackTrace()}");
		ActorAndStackTrace popped = _abilityTargets.Pop();
		Assert.AreEqual(popped.actor, actor, $"Pop target mismatch. Stack has {popped.actor.DisplayName}, popping {actor.DisplayName}\n" +
			$"Pushed from {popped.stack}\nPopped from {GetStackTrace()}");
	}

	public AbstractActor abilityTarget {
		get {
			return _abilityTargets.TryPeek(out ActorAndStackTrace result) ? result.actor : null;
		}
	}
}
