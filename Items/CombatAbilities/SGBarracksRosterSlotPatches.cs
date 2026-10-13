using BattleTech;
using BattleTech.UI;
using BattleTech.UI.Tooltips;
using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class SGBarracksRosterSlotPatches {
	[HarmonyPatch(typeof(SGBarracksRosterSlot), nameof(SGBarracksRosterSlot.Refresh))]
	[HarmonyPostfix]
	public static void Refresh(SGBarracksRosterSlot __instance) {
		List<AbilityDef> abilities = SimGameState.GetPrimaryPilotAbilities(__instance.pilot.pilotDef);
		for (int i = 0; i < abilities.Count; ++i) {
			AbilityDef ability = abilities[i];
			bool isAbilityLocked = CombatAbilityUtils.BTAbilityIDsToAPIDs.TryGetValue(ability.Id, out long apId) &&
				!ArchipelagoBridge.instance.itemsHandler.HasItem(apId);

			Main.Log.LogDebug($"Refresh of {__instance} with pilot {__instance.pilot.Callsign}, ability {ability.Id} Locked? {isAbilityLocked}");

			if (isAbilityLocked) {
				__instance.abilities[i].color = Color.gray;
				BaseDescriptionDef oldDescription = (BaseDescriptionDef)__instance.AbilityReferences[i].defaultStateData.objectValue;
				BaseDescriptionDef description = new BaseDescriptionDef(oldDescription.Id, CombatAbilityUtils.AbilityLockedName(oldDescription.Name),
					CombatAbilityUtils.AbilityLockedDescription(), oldDescription.Icon);
				__instance.AbilityReferences[i].SetDefaultStateData(TooltipUtilities.GetStateDataFromObject(description));
			} else
				__instance.abilities[i].color = Color.white;
		}
	}
}
