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

	private static readonly string BULWARK_DETAILS = "PASSIVE: COVER and GUARDED states both provide {0}% damage reduction rather than 20% damage " +
		"reduction. COVER and GUARDED together provide {1}% damage reduction.";
	public static string GetBulwarkAPDetails() {
		float bulwarkDR = ArchipelagoBridge.instance.itemsHandler.GetBulwarkDamageReduction();
		float guardLevelTwoDR = Constants.COVER_OR_GUARDED_DAMAGE_REDUCTION + bulwarkDR;
		float guardLevelThreeDR = (Constants.COVER_OR_GUARDED_DAMAGE_REDUCTION * 2.0f) + bulwarkDR;

		int guardLevelTwoPercent = Mathf.RoundToInt(guardLevelTwoDR * 100.0f);
		int guardLevelThreePercent = Mathf.RoundToInt(guardLevelThreeDR * 100.0f);
		return string.Format(BULWARK_DETAILS, guardLevelTwoPercent, guardLevelThreePercent);
	}

	private static readonly string SENSOR_LOCK_DETAILS = "ACTION: Select a target within sensor range to reveal it until the end of the current " +
		"round and remove {0} of its EVASIVE charges. The target also gains +{1} SENSORS IMPAIRED effect.";
	public static string GetSensorLockAPDetails() {
		ItemsHandler itemsHandler = ArchipelagoBridge.instance.itemsHandler;
		int pipsStripped = itemsHandler.GetSensorLockPipsStripped();
		int impairedStacks = itemsHandler.GetSensorLockImpairedStacks();
		return string.Format(SENSOR_LOCK_DETAILS, pipsStripped, impairedStacks);
	}

	// Can't patch certain constants such as CombatGameConstants.CombatResolutionConstants.GlancingBlowDamageMultipler directly
	// because they're fields, not properties.
	// Keep track of an ability's source and/or target while CombatGameConstants are accessed to determine if we need to override any constants.
	public AbstractActor abilitySource {
		get;
		set {
			if (value != null)
				Assert.IsNull(field);

			field = value;
		}
	} = null;
	public AbstractActor abilityTarget {
		get;
		set {
			if (value != null)
				Assert.IsNull(field);

			field = value;
		}
	} = null;
}
