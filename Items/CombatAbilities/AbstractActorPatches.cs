using BattleTech;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class AbstractActorPatches {

	public static bool HasAbility(this AbstractActor actor, long itemId) {
		return !actor.team.IsLocalPlayer || ArchipelagoBridge.instance.itemsHandler.HasItem(itemId);
	}

	[HarmonyPatch(typeof(AbstractActor), nameof(AbstractActor.WorkingJumpjets), MethodType.Getter)]
	[HarmonyPostfix]
	public static void WorkingJumpJets(AbstractActor __instance, ref int __result) {
		__result *= __instance.HasAbility(ItemsHandler.JUMP_JETS_ITEM_ID) ? 1 : 0;
	}

	// Can't do this in AmmunitionBox.InitStats because AmmunitionBox.parent.team is not yet assigned
	[HarmonyPatch(typeof(AbstractActor), nameof(AbstractActor.AddToTeam))]
	[HarmonyPostfix]
	public static void AddToTeam(AbstractActor __instance, Team team) {
		Main.Log.LogDebug($"Adding {__instance.DisplayName} to {team.DisplayName}");
		if (team.IsLocalPlayer) {
			foreach (AmmunitionBox ammoBox in __instance.ammoBoxes) {
				int newCapacity = ArchipelagoBridge.instance.itemsHandler.GetAmmoBinCapacity(ammoBox.AmmoCapacity);
				Main.Log.LogDebug($"\tSetting {ammoBox.Name}.ammo to {newCapacity}");

				ammoBox.statCollection.Set("CurrentAmmo", newCapacity);
				ammoBox.statCollection.Set("AmmoCapacity", newCapacity);
			}
		}
	}

	[HarmonyPatch(typeof(AbstractActor), nameof(AbstractActor.OffensivePushCost), MethodType.Getter)]
	[HarmonyPostfix]
	public static void OffensivePushCost(AbstractActor __instance, ref int __result) {
		if (__instance.team.IsLocalPlayer) {
			int precisionShotCostModifier = ArchipelagoBridge.instance.itemsHandler.GetPrecisionShotCostModifier();
			__result += precisionShotCostModifier;
		}
	}

	[HarmonyPatch(typeof(AbstractActor), nameof(AbstractActor.DefensivePushCost), MethodType.Getter)]
	[HarmonyPostfix]
	public static void DefensivePushCost(AbstractActor __instance, ref int __result) {
		if (__instance.team.IsLocalPlayer) {
			int vigilanceCostModifier = ArchipelagoBridge.instance.itemsHandler.GetVigilanceCostModifier();
			__result += vigilanceCostModifier;
		}
	}
}
