using BattleTech;
using BattleTech.UI;
using HarmonyLib;
using Localize;
using System.Text.RegularExpressions;
using UnityEngine;
using static BattleTech.UI.CharacterCreationOptionsPanel;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class CombatHUDSidePanelHoverElementPatches {
	[HarmonyPatch(typeof(CombatHUDSidePanelHoverElement), nameof(CombatHUDSidePanelHoverElement.InitForDoneWithMech))]
	[HarmonyPostfix]
	public static void InitForDoneWithMech(CombatHUDSidePanelHoverElement __instance, bool sprintedLastRound, bool hasBulwarkAbility) {
		if (sprintedLastRound)
			return;

		float apTargetGuardedDR = ArchipelagoBridge.instance.itemsHandler.GetGuardedDamageReduction();
		int apTargetGuardedDRPercent = Mathf.RoundToInt(apTargetGuardedDR * 100.0f);

		float apTargetGuardedBulwarkDR = ArchipelagoBridge.instance.itemsHandler.GetBulwarkDamageReduction();
		int apTargetGuardedBulwarkDRPercent = Mathf.RoundToInt(apTargetGuardedBulwarkDR * 100.0f);

		if (hasBulwarkAbility)
			__instance.Description = new Text($"Remove UNSTEADY and end this 'Mech's turn. Gain GUARDED (" +
				$"{apTargetGuardedDRPercent + apTargetGuardedBulwarkDRPercent}% damage reduction against ranged attacks to the front and side) " +
				$"and ENTRENCHED (50% stability damage reduction).");
		else
			__instance.Description = new Text($"Remove UNSTEADY and end this 'Mech's turn. Gain GUARDED (" +
				$"{apTargetGuardedDRPercent}% damage reduction against ranged attacks to the front and side) " +
				$"and ENTRENCHED (50% stability damage reduction).");
	}

	[HarmonyPatch(typeof(CombatHUDSidePanelHoverElement), nameof(CombatHUDSidePanelHoverElement.InitForAbility))]
	[HarmonyPostfix]
	public static void InitForAbility(CombatHUDSidePanelHoverElement __instance, Ability ability) {
		string abilityId = ability?.Def?.Id;
		if (abilityId == null || !CombatAbilityUtils.BTAbilityIDsToAPIDs.TryGetValue(abilityId, out long apId))
			return;

		if (!ArchipelagoBridge.instance.itemsHandler.HasItem(apId)) {
			__instance.Title = new Localize.Text(CombatAbilityUtils.AbilityLockedName(ability.Def.Description.Name));
			__instance.Description = new Localize.Text(CombatAbilityUtils.AbilityLockedDescription());
		}
	}

	[HarmonyPatch(typeof(CombatHUDSidePanelHoverElement), nameof(CombatHUDSidePanelHoverElement.InitForSelectionState))]
	[HarmonyPostfix]
	public static void InitForSelectionState(CombatHUDSidePanelHoverElement __instance, SelectionType SelectionType, AbstractActor actor) {
		switch (SelectionType) {
			case SelectionType.Jump:
				if (!ArchipelagoBridge.instance.itemsHandler.HasItem(ItemsHandler.JUMP_JETS_ITEM_ID)) {
					__instance.Title = new Localize.Text(CombatAbilityUtils.AbilityLockedName(
						__instance.HUD.Combat.Constants.CombatUIConstants.JumpDescription.Name));
					__instance.Description = new Localize.Text(CombatAbilityUtils.AbilityLockedDescription());
				}
				break;
			case SelectionType.FireMorale:
				if (ArchipelagoBridge.instance.itemsHandler.HasItem(ItemsHandler.PRECISION_SHOT_ITEM_ID)) {
					int cost = actor.OffensivePushCost; // patched to factor in AP modifiers
					Regex costReplacementRegex = new Regex(@"\d\d Resolve");
					__instance.Description = new Localize.Text(costReplacementRegex.Replace(__instance.Description.ToString(), $"{cost} Resolve"));
				} else {
					__instance.Title = new Localize.Text(CombatAbilityUtils.AbilityLockedName(
						__instance.HUD.Combat.Constants.CombatUIConstants.MoraleAttackDescription.Name));
					__instance.Description = new Localize.Text(CombatAbilityUtils.AbilityLockedDescription());
				}
				break;
			case SelectionType.ConfirmMorale:
				if (ArchipelagoBridge.instance.itemsHandler.HasItem(ItemsHandler.VIGILANCE_ITEM_ID)) {
					int cost = actor.DefensivePushCost; // patched to factor in AP modifiers
					Regex costReplacementRegex = new Regex(@"\d\d Resolve");
					__instance.Description = new Localize.Text(costReplacementRegex.Replace(__instance.Description.ToString(), $"{cost} Resolve"));
				} else {
					__instance.Title = new Localize.Text(CombatAbilityUtils.AbilityLockedName(
						__instance.HUD.Combat.Constants.CombatUIConstants.MoraleDefendDescription.Name));
					__instance.Description = new Localize.Text(CombatAbilityUtils.AbilityLockedDescription());
				}
				break;
		}
	}
}
