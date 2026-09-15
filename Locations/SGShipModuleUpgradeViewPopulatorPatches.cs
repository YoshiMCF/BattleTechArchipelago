using Archipelago.MultiClient.Net.Models;
using BattleTech;
using BattleTech.UI;
using BattleTech.UI.TMProWrapper;
using HarmonyLib;
using HBS.Collections.Generic;
using Org.BouncyCastle.Math.Raw;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class SGShipModuleUpgradeViewPopulatorPatches {
	private static readonly Dictionary<string, long> _argoLocationsToIDs = new Dictionary<string, long>();
	static SGShipModuleUpgradeViewPopulatorPatches() {
		foreach (KeyValuePair<long, string> kvp in LocationsHandler.argoUpgradesByAPId) {
			_argoLocationsToIDs.Add(kvp.Value, kvp.Key);
		}
	}

	[HarmonyPatch(typeof(SGShipModuleUpgradeViewPopulator), nameof(SGShipModuleUpgradeViewPopulator.Populate))]
	[HarmonyPostfix]
	public static void Populate(SGShipModuleUpgradeViewPopulator __instance, SimGameState sim, ShipModuleUpgrade upgrade) {
		foreach (LocalizableText field in __instance.EffectsList)
			field.ClearText();

		bool foundValue = _argoLocationsToIDs.TryGetValue(upgrade.Description.Id, out long id);
		if (!foundValue) {
			__instance.SetDetailText($"This ship location does not unlock anything.");
			return;
		}

		if (ArchipelagoBridge.instance.scoutedLocations.TryGetValue(id, out ScoutedItemInfo item)) {
			__instance.SetDetailText(item);
		} else {
			ArchipelagoBridge.instance.ScoutLocation(id);
			// TODO different message if disconnected
			// TODO different message if Argo scouting id disabled in options
			__instance.SetDetailText("Loading, please wait"); // TODO different message if disconnected
			__instance.StartCoroutine(WaitForScoutLocation(__instance, id));
		}
	}

	private static IEnumerator WaitForScoutLocation(SGShipModuleUpgradeViewPopulator self, long id) {
		ScoutedItemInfo item = null;
		do {
			yield return null;
		} while (!ArchipelagoBridge.instance.scoutedLocations.TryGetValue(id, out item));
		self.SetDetailText(item);
	}

	private static void SetDetailText(this SGShipModuleUpgradeViewPopulator self, ScoutedItemInfo item) {
		self.SetDetailText($"Unlocks {item.ItemDisplayName} for {item.Player.Name}");
	}

	private static void SetDetailText(this SGShipModuleUpgradeViewPopulator self, string text) {
		foreach (LocalizableText field in self.DetailsFields)
			field.SetText(text);
	}
}
