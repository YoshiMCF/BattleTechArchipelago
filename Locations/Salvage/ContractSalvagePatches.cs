using Archipelago.MultiClient.Net.Models;
using BattleTech;
using HarmonyLib;
using System.Collections.Generic;
using System.Globalization;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class ContractSalvagePatches {
	[HarmonyPatch(typeof(Contract), nameof(Contract.GetPotentialSalvage))]
	[HarmonyPostfix]
	public static void GetPotentialSalvage(Contract __instance, ref List<SalvageDef> __result) {
		float apSalvageChance = ArchipelagoBridge.instance.GetSalvageDropChance();
		if (UnityEngine.Random.value > apSalvageChance)
			return;

		long? salvageId = ArchipelagoBridge.instance.locationsHandler.GetUnclaimedSalvageId();
		if (!salvageId.HasValue)
			return;

		// None of this gets shown to the player, but Id and UIName may be used to break ties when sorting.
		// Also this field is not null-checked.
		DescriptionDef description = new DescriptionDef(Id: $"{nameof(BattleTechArchipelago)} {salvageId.Value}", Name: "Name", Details: "Details",
				Icon: "Icon", Cost: 0, Rarity: 0.0f, Purchasable: false, Manufacturer: "Manufacturer", Model: "Model",
				UIName: $"{nameof(BattleTechArchipelago)} {salvageId.Value}");

		SalvageDef apSalvage = new SalvageDef {
			Type = SalvageDef.SalvageType.COMPONENT,
			ComponentType = SalvageUtils.AP_SALVAGE_COMPONENT_TYPE, // Used to sort in inventory screens, and identify this as an AP item in AAR_SalvageScreenPatches
			Description = description,
			Count = 1,
			Weight = 5, // Most things have either 3 or 6
			RewardID = salvageId.Value.ToString(CultureInfo.InvariantCulture)
		};

		__result.Add(apSalvage);
	}

	[HarmonyPatch(typeof(Contract), nameof(Contract.FinalizeSalvage))]
	[HarmonyPostfix]
	public static void FinalizeSalvage(Contract __instance, List<SalvageDef> priorityItems) {
		for (int i = __instance.SalvageResults.Count - 1; i >= 0; --i) {
			SalvageDef salvage = __instance.SalvageResults[i];
			if (salvage.ComponentType == SalvageUtils.AP_SALVAGE_COMPONENT_TYPE) {
				ArchipelagoBridge.instance.locationsHandler.CompleteSalvageLocationCheck(long.Parse(salvage.RewardID));
				__instance.SalvageResults.RemoveAt(i);
			}
		}
	}
}
