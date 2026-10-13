using BattleTech;
using BattleTech.UI;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class CombatHUDButtonBasePatches {
	[HarmonyPatch(typeof(CombatHUDButtonBase), nameof(CombatHUDButtonBase.setState))]
	[HarmonyPostfix]
	public static void SetState(CombatHUDButtonBase __instance, CombatHUDButtonBase.ButtonState newState, AbstractActor actor) {

		const CombatHUDButtonBase.ButtonState STATE_FOR_NO_AP_ITEM = CombatHUDButtonBase.ButtonState.Unavailable;

		if (newState == STATE_FOR_NO_AP_ITEM)
			return; // If this patch does anything, it'll change state to STATE_FOR_NO_AP_ITEM.

		CombatHUDActionButton actionButton = __instance as CombatHUDActionButton;

		string abilityId = actionButton?.Ability?.Def?.Id;
		if (abilityId == null || !CombatAbilityUtils.BTAbilityIDsToAPIDs.TryGetValue(abilityId, out long apId))
			return;

		if (!ArchipelagoBridge.instance.itemsHandler.HasItem(apId)) {
			__instance.state = STATE_FOR_NO_AP_ITEM;
			__instance.RefreshColors(actor);
		}
	}
}
