using BattleTech;
using HarmonyLib;
using System.Globalization;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class MechComponentDefPatches {
	[HarmonyPatch(typeof(MechComponentDef), nameof(MechComponentDef.Description), MethodType.Getter)]
	[HarmonyPostfix]
	public static void GetDescription(MechComponentDef __instance, DescriptionDef __result) {
		AmmunitionBoxDef ammoBox = __instance as AmmunitionBoxDef;
		if (ammoBox == null || __result == null)
			return;

		// This gets called from the title screen while loading into a game, before APBridge is created
		ItemsHandler itemsHandler = ArchipelagoBridge.instance?.itemsHandler;
		if (itemsHandler == null)
			return;

		string oldCapacity = ammoBox.Capacity.ToString(CultureInfo.InvariantCulture);
		string newCapacity = itemsHandler.GetAmmoBinCapacity(ammoBox.Capacity).ToString(CultureInfo.InvariantCulture);

		__result.Details = __result.Details.Replace($" {oldCapacity} ", $" {newCapacity} ");
	}
}
