using BattleTech;
using BattleTech.Save.SaveGameStructure;
using HarmonyLib;
using UnityEngine;
using static Localize.Date;
using static RootMotion.FinalIK.InteractionTrigger;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class DesignMaskDefPatches {
	[HarmonyPatch(typeof(DesignMaskDef), nameof(DesignMaskDef.Description), MethodType.Getter)]
	[HarmonyPostfix]
	public static void GetDescription(DesignMaskDef __instance, ref BaseDescriptionDef __result) {
		int playerCoverDRPercent = Mathf.RoundToInt(ArchipelagoBridge.instance.itemsHandler.GetCoverDamageReduction() * 100.0f);

		// Do not use __instance.Id here. It's implmented as this.Description.Id, which causes infinite recursion in this context.
		switch (__result.Id) {
			case "DesignMaskDestroyedBuilding":
				__result.Details = $"Destroyed Buildings reduce movement and spotting distance, but they provide COVER ({playerCoverDRPercent}% " +
					$"player / 20% damage reduction against ranged attacks to the front and side).";
				break;
			case "DesignMaskForest":
				__result.Details = $"Forest reduces movement and spotting distance, and provides COVER ({playerCoverDRPercent}% player / " +
					$"20% non-player damage reduction against ranged attacks to the front and side; stacks with GUARDED).";
				break;
			case "DesignMaskWhirlwind":
				__result.Details = $"Whirlwinds reduce movement and spotting distance, but they provide COVER ({playerCoverDRPercent}% player / " +
					$"20% damage reduction against ranged attacks to the front and side).";
				break;
		}
	}
}
