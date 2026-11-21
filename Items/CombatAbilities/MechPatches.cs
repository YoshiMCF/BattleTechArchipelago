using BattleTech;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class MechPatches {
	[HarmonyPatch(typeof(Mech), nameof(Mech.VentCoolant))]
	[HarmonyPrefix]
	public static void VentCoolantPrefix(Mech __instance) {
		ArchipelagoBridge.instance.itemsHandler.combatAbilityUtils.PushAbilitySource(__instance);
	}

	[HarmonyPatch(typeof(Mech), nameof(Mech.VentCoolant))]
	[HarmonyPostfix]
	public static void VentCoolantPostfix(Mech __instance) {
		ArchipelagoBridge.instance.itemsHandler.combatAbilityUtils.PopAbilitySource(__instance);
	}
}
