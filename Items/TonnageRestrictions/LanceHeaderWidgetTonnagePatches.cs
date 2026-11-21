using BattleTech;
using BattleTech.UI;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class LanceHeaderWidgetTonnagePatches {
	[HarmonyPatch(typeof(LanceHeaderWidget), nameof(LanceHeaderWidget.SetData))]
	[HarmonyPostfix]
	public static void SetData(LanceHeaderWidget __instance, Contract contract) {
		if (!LanceLoadoutTonnageUtils.instance.UseArchipelagoTonnageRestrictions(contract?.Override))
			return;

		int maxLanceTonnage = ArchipelagoBridge.instance.itemsHandler.GetLanceTonnage();
		if (maxLanceTonnage >= Constants.MAX_LANCE_TONNAGE)
			return;

		__instance.lanceMaxTonnage = maxLanceTonnage;

		if (__instance.dropTonnageElement != null)
			__instance.dropTonnageElement.SetActive(true);
		if (__instance.dropTonnageText != null)
			__instance.dropTonnageText.SetText("Maximum {0} Tons", new object[] { maxLanceTonnage });
	}
}
