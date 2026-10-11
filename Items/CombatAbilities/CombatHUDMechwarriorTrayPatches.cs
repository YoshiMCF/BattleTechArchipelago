using Archipelago.MultiClient.Net.Models;
using BattleTech;
using BattleTech.UI;
using HarmonyLib;
using System.Collections.Generic;
using System.Text;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class CombatHUDMechwarriorTrayPatches {
	private static Dictionary<string, long> BTAbilityIDsToAPIDs = new Dictionary<string, long> {
		{ "AbilityDefG5", ItemsHandler.MULTI_TARGET_ITEM_ID },
		{ "AbilityDefG8", ItemsHandler.BREACHING_SHOT_ITEM_ID },
		{ "AbilityDefGu5", ItemsHandler.BULWARK_ITEM_ID },
		{ "AbilityDefGu8", ItemsHandler.COOLANT_VENT_ITEM_ID },
		{ "AbilityDefP5", ItemsHandler.SURE_FOOTING_ITEM_ID },
		{ "AbilityDefP8", ItemsHandler.ACE_PILOT_ITEM_ID },
		{ "AbilityDefT5A", ItemsHandler.SENSOR_LOCK_ITEM_ID },
		{ "AbilityDefT8A", ItemsHandler.MASTER_TACTICIAN_ITEM_ID }
	};

	// TODO modify tooltips
	// TODO modify level up screen
	// TODO modify AbstractActor.HasBulwarkAbility, etc.
	// TODO remove passives (probably need to add something to Ability.cs)
	// TODO LanceMechWarriorSlot.Init shows abilities. *** Maybe easier to strip out from PilotDef.AbilityDefs's getter? No, that would remove them entirely, not show them as disabled ***

	[HarmonyPatch(typeof(CombatHUDMechwarriorTray), nameof(CombatHUDMechwarriorTray.ResetMechwarriorButtons))]
	[HarmonyPostfix]
	public static void ResetMechwarriorButtons(CombatHUDMechwarriorTray __instance, AbstractActor actor) {
		if (!ArchipelagoBridge.instance.itemsHandler.HasItem(ItemsHandler.PRECISION_SHOT_ITEM_ID))
			__instance.MoraleButtons[0].DisableButton();
		if (!ArchipelagoBridge.instance.itemsHandler.HasItem(ItemsHandler.VIGILANCE_ITEM_ID))
			__instance.MoraleButtons[1].DisableButton();

		/*
		Mech mech = actor as Mech;
		if (mech != null) {
			Pilot pilot = mech.GetPilot();
			StringBuilder str = new StringBuilder();
			str.Append($"{pilot.Name}: ");
			string abilities = pilot.Abilities.Join((Ability a) => a.Def.Id);
			str.Append($"Abilities [{abilities}]");
			string actives = pilot.ActiveAbilities.Join((Ability a) => a.Def.Id);
			str.Append($"Actives [{actives}]");
			string passives = pilot.PassiveAbilities.Join((Ability a) => a.Def.Id);
			str.Append($"Passives [{passives}]");
			string auras = pilot.AuraAbilities.Join((Ability a) => a.Def.Id);
			str.Append($"Auras [{auras}]");
			string oninjured = pilot.OnInjuredAbilities.Join((Ability a) => a.Def.Id);
			str.Append($"OnInjured [{oninjured}]");
			string onreserve = pilot.OnReserveAbilities.Join((Ability a) => a.Def.Id);
			str.Append($"OnReserve [{onreserve}]");
			Main.Log.LogDebug(str.ToString()); // TODO look at this
		}
		*/

		/*
		// TODO something else is reactivating these
		foreach (CombatHUDActionButton button in __instance.AbilityButtons) {
			string btAbilityID = button.Ability?.Def.Id;
			if (btAbilityID != null && BTAbilityIDsToAPIDs.TryGetValue(btAbilityID, out long apItemId) && !items.HasItemById(apItemId))
				button.DisableButton();
		}
		*/
	}
}
