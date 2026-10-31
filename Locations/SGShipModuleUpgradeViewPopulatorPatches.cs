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

		bool shouldShowItem = ArchipelagoBridge.instance.AutoScoutArgoLocations() ||
			ArchipelagoBridge.instance.locationsHandler.IsArgoResearchComplete(id);
		if (shouldShowItem) {
			if (ArchipelagoBridge.instance.scoutedLocations.TryGetValue(id, out SerializableItemInfo item)) {
				__instance.SetDetailText($"Awarded {item.ItemDisplayName} for {item.Player.Name}");
			} else {
				// TODO different message if disconnected
				__instance.SetDetailText("Loading, please wait");
				ArchipelagoBridge.instance.ScoutLocation(id);
				__instance.StartCoroutine(WaitForScoutLocation(__instance, id));
			}
		} else
			__instance.SetDetailText("Location rewards are hidden until the upgrade is complete.");
	}

	private static IEnumerator WaitForScoutLocation(SGShipModuleUpgradeViewPopulator self, long id) {
		SerializableItemInfo item = null;
		do {
			yield return null;
		} while (!ArchipelagoBridge.instance.scoutedLocations.TryGetValue(id, out item));
		self.SetDetailText(item);
	}

	private static void SetDetailText(this SGShipModuleUpgradeViewPopulator self, SerializableItemInfo item) {
		self.SetDetailText($"Awards {item.ItemDisplayName} for {item.Player.Name}.");
	}

	private static void SetDetailText(this SGShipModuleUpgradeViewPopulator self, string text) {
		foreach (LocalizableText field in self.DetailsFields)
			field.SetText(text);
	}
}
