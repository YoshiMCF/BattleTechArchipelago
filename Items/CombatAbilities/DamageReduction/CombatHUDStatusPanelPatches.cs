using BattleTech;
using BattleTech.UI;
using HarmonyLib;
using HBS;
using Localize;
using System;
using UnityEngine;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class CombatHUDStatusPanelPatches {
	[HarmonyPatch(typeof(CombatHUDStatusPanel), nameof(CombatHUDStatusPanel.ShowGuardedIndicator))]
	[HarmonyPrefix]
	public static bool ShowGuardedIndicator(CombatHUDStatusPanel __instance, AbstractActor actor, int guardLevel) {
		if (!actor.team.IsLocalPlayer)
			return true;

		if (actor.HasCover) {
			int coverDRPercent = Mathf.RoundToInt(ArchipelagoBridge.instance.itemsHandler.GetCoverDamageReduction() * 100.0f);
			__instance.ShowBuff(LazySingletonBehavior<UIManager>.Instance.UILookAndColorConstants.StatusCoverIcon,
				new Text("COVER"),
				new Text($"{coverDRPercent}% damage reduction against ranged attacks to the front and side.\nStacks with GUARDED."),
				__instance.effectIconScale);
		}

		if (actor.BracedLastRound)
			__instance.ShowGuarded(actor);

		if (actor.HasCover || actor.BracedLastRound)
			__instance.ShowBulwark(actor);

		return false;
	}

	[HarmonyPatch(typeof(CombatHUDStatusPanel), nameof(CombatHUDStatusPanel.ShowGuarded))]
	[HarmonyPrefix]
	public static bool ShowGuarded(CombatHUDStatusPanel __instance, AbstractActor actor) {
		if (!actor.team.IsLocalPlayer)
			return true;

		int guardedDRPercent = Mathf.RoundToInt(ArchipelagoBridge.instance.itemsHandler.GetGuardedDamageReduction() * 100.0f);
		__instance.ShowBuff(LazySingletonBehavior<UIManager>.Instance.UILookAndColorConstants.StatusGuarded, 
			new Text("GUARDED"),
			new Text($"{guardedDRPercent}% damage reduction against ranged attacks to the front and side.\nStacks with COVER.\n" +
			$"GUARDED is countered by any Melee attack, and ignored by BREACHING SHOT."),
			__instance.effectIconScale);
		return false;
	}

	[HarmonyPatch(typeof(CombatHUDStatusPanel), nameof(CombatHUDStatusPanel.ShowBulwark))]
	[HarmonyPrefix]
	public static bool ShowBulwark(CombatHUDStatusPanel __instance, AbstractActor actor) {
		if (!actor.team.IsLocalPlayer)
			return true;

		if (actor.HasBulwarkAbility) {
			int bulwarkDRPercent = Mathf.RoundToInt(ArchipelagoBridge.instance.itemsHandler.GetBulwarkDamageReduction() * 100.0f);
			__instance.ShowBuff(LazySingletonBehavior<UIManager>.Instance.UILookAndColorConstants.StatusGuardedBulwark,
				new Text("BULWARK"),
				new Text($"Additional {bulwarkDRPercent}% damage reduction against ranged attacks to the front and side."),
				__instance.effectIconScale);
		}
		return false;
	}
}
