using BattleTech;
using UnityEngine.Assertions;

namespace BattleTechArchipelago;

public static class StatCollectionExtensions {
	public static Statistic GetOrCreateStatistic<T>(this StatCollection self, string name, T defaultValue, Statistic.Validator<T> validator = null) {
		Statistic stat = self.GetStatistic(name);
		if (stat == null) {
			stat = self.AddStatistic<T>(name, defaultValue, validator);
		} else {
			Assert.AreEqual(stat.ValueType(), typeof(T));
		}

		return stat;
	}
}
