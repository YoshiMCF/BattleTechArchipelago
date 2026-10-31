using BattleTech;
using BattleTech.UI;
using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class RewardsPopupPatches {
	[HarmonyPatch(typeof(RewardsPopup), nameof(RewardsPopup.GetFirstItem))]
	[HarmonyPrefix]
	public static bool GetFirstItem(RewardsPopup __instance) {
		// Default implmentation just gets the first item in the list without sorting
		__instance.GetRarestItem();
		return false;
	}
}
