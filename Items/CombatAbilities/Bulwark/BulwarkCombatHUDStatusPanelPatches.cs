using BattleTech;
using BattleTech.UI;
using HarmonyLib;
using HBS;
using Localize;
using System;
using UnityEngine;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class BulwarkCombatHUDStatusPanelPatches {
	[HarmonyPatch(typeof(CombatHUDStatusPanel), nameof(CombatHUDStatusPanel.ShowBulwark))]
	[HarmonyPrefix]
	public static bool ShowBulwark(CombatHUDStatusPanel __instance, AbstractActor actor) {
		if (!actor.team.IsLocalPlayer)
			return true;

		int bulwarkDRPercent = Mathf.RoundToInt(ArchipelagoBridge.instance.itemsHandler.GetBulwarkDamageReduction() * 100.0f);
		if (actor.HasBulwarkAbility) {
			__instance.ShowBuff(LazySingletonBehavior<UIManager>.Instance.UILookAndColorConstants.StatusGuardedBulwark,
				new Text("BULWARK"),
				new Text($"Additional {bulwarkDRPercent}% damage reduction against ranged attacks to the front and side."),
				__instance.effectIconScale);
		}
		return false;
	}
}
