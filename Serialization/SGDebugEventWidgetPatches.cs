
using BattleTech;
using BattleTech.UI;
using HarmonyLib;
using HBS.Collections;

namespace BattleTechArchipelago;

[HarmonyPatch]
public class SGDebugEventWidgetPatches {
	[HarmonyPatch(typeof(SGDebugEventWidget), nameof(SGDebugEventWidget.GetStatAndTags))]
	[HarmonyPostfix]
	public static void GetStatsAndTags(SGDebugEventWidget __instance, ref TagSet tags, ref StatCollection stats) {
		// Save data is a long json string that messes up how this widget displays. Remove it.
		stats.RemoveStatistic(SimGameStateSerializationPatches.STAT_NAME);
	}
}
