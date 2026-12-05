using BattleTech;
using System.Collections.Generic;

namespace BattleTechArchipelago;

public static class ContractUtils {
	// Contract type values are from BattleTech_Data/StreamingAssets/data/enums/ContractType.json
	public static IReadOnlyDictionary<int, long> ContractTypeToAPID = new Dictionary<int, long> {
		{ 15, 1900 }, // Ambush Convoy
		{ 10, 2000 }, // Assassinate
		{ 7, 2100 }, // Capture Base
		{ 8, 2200 }, // Capture Escort
		{ 11, 2300 }, // Defend Base
		{ 6, 2400 }, // Destroy Base
		{ 9, 2500 }, // Rescue
		{ 3, 2600 }, // Simple Battle
		{ 52, 2700 }, // Three Way Battle
		{ 50, 2800 }, // Fire Mission
		{ 53, 2900 } // Attack Defend
	};

}
