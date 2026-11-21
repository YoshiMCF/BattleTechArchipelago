using BattleTech;
using System;
using System.IO;

namespace BattleTechArchipelago;

public static class StatisticEffectDataExtensions {
	public static StatisticEffectData CreateCopy(this StatisticEffectData self) {
		StatisticEffectData result = new StatisticEffectData {
			appliesEachTick = self.appliesEachTick,
			effectsPersistAfterDestruction = self.effectsPersistAfterDestruction,
			statName = self.statName,
			operation = self.operation,
			modValue = self.modValue,
			modType = self.modType,
			additionalRules = self.additionalRules,
			targetCollection = self.targetCollection,
			targetWeaponCategoryID = self.targetWeaponCategoryID,
			targetWeaponType = self.targetWeaponType,
			targetWeaponSubType = self.targetWeaponSubType,
			targetAmmoCategoryID = self.targetAmmoCategoryID
		};
		return result;
	}
}
