using System.Collections.Generic;

namespace BattleTechArchipelago;

public static class CombatAbilityUtils {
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
}
