using BattleTech;
using BattleTech.UI;
using HarmonyLib;
using System.Collections.Generic;

namespace BattleTechArchipelago;

// ItemCollectionDefs are awkward and overkill for my purposes.
[HarmonyPatch]
public static class ItemCacheData {
	public readonly record struct BTItem(string id, ShopItemType type, int amount);

	private static readonly BTItem[] ENERGY_WEAPONS = {
		new BTItem("Weapon_Laser_MediumLaser_2-Magna", ShopItemType.Weapon, 4),
		new BTItem("Weapon_Laser_MediumLaser_3-Diverse_Optics", ShopItemType.Weapon, 6),
		new BTItem("Weapon_Laser_MediumLaserPulse_2-Magna400P", ShopItemType.Weapon, 2),
		new BTItem("Weapon_Laser_MediumLaserER_2-BrightBloom", ShopItemType.Weapon, 2),
		new BTItem("Weapon_Laser_LargeLaser_3-Magna", ShopItemType.Weapon, 3),
		new BTItem("Weapon_Laser_LargeLaserPulse_2-Exostar", ShopItemType.Weapon, 2),
		new BTItem("Weapon_Laser_LargeLaserER_2-BlazeFire", ShopItemType.Weapon, 3),
		new BTItem("Weapon_PPC_PPC_2-Ceres_Arms" /*stb*/, ShopItemType.Weapon, 4),
		new BTItem("Weapon_PPC_PPC_2-Donal" /*dmg*/, ShopItemType.Weapon, 3),
		new BTItem("Weapon_PPC_PPC_2-Tiegart" /*acc*/, ShopItemType.Weapon, 3),
		new BTItem("Weapon_PPC_PPCER_2-TiegartMagnum", ShopItemType.Weapon, 2),
		new BTItem("Weapon_PPC_PPCSnub_2-Ceres_Arms" /*stb*/, ShopItemType.Weapon, 3),
		new BTItem("Weapon_PPC_PPCSnub_2-Donal" /*dmg*/, ShopItemType.Weapon, 2),
		new BTItem("Weapon_PPC_PPCSnub_2-Magna" /*-heat*/, ShopItemType.Weapon, 2),
	};

	private static readonly BTItem[] MISSILE_WEAPONS = {
		new BTItem("Weapon_SRM_SRM2_3-Valiant", ShopItemType.Weapon, 4),
		new BTItem("Weapon_SRM_SRM4_3-Valiant", ShopItemType.Weapon, 2),
		new BTItem("Weapon_SRM_SRM6_3-Valiant", ShopItemType.Weapon, 1),
		new BTItem("Weapon_LRM_LRM5_2-Telos", ShopItemType.Weapon, 3),
		new BTItem("Weapon_LRM_LRM10_2-Telos", ShopItemType.Weapon, 2),
		new BTItem("Weapon_LRM_LRM15_2-Telos", ShopItemType.Weapon, 2),
		new BTItem("Weapon_LRM_LRM20_2-Telos", ShopItemType.Weapon, 1), // dmg 
		new BTItem("Weapon_LRM_LRM5_3-Zeus", ShopItemType.Weapon, 3),
		new BTItem("Weapon_LRM_LRM10_3-Zeus", ShopItemType.Weapon, 2),
		new BTItem("Weapon_LRM_LRM15_3-Zeus", ShopItemType.Weapon, 2),
		new BTItem("Weapon_LRM_LRM20_3-Zeus", ShopItemType.Weapon, 1),
	};

	private static readonly BTItem[] BALLISTIC_WEAPONS = {
		new BTItem("Weapon_Autocannon_AC2_2-Kali_Yama", ShopItemType.Weapon, 4),
		new BTItem("Weapon_Autocannon_AC5_2-Kali_Yama", ShopItemType.Weapon, 3),
		new BTItem("Weapon_Autocannon_AC10_2-Kali_Yama", ShopItemType.Weapon, 2), // dmg 
		new BTItem("Weapon_Autocannon_AC2_3-Imperator", ShopItemType.Weapon, 4),
		new BTItem("Weapon_Autocannon_AC5_3-Mydron", ShopItemType.Weapon, 3),
		new BTItem("Weapon_Autocannon_AC10_3-Federated", ShopItemType.Weapon, 2),
		new BTItem("Weapon_Autocannon_AC20_3-Kali_Yama", ShopItemType.Weapon, 1),
		new BTItem("Weapon_Gauss_Gauss_2-M9", ShopItemType.Weapon, 1),
		new BTItem("Weapon_Autocannon_LB2X_2-Defiance", ShopItemType.Weapon, 2),
		new BTItem("Weapon_Autocannon_LB5X_2-GM", ShopItemType.Weapon, 2),
		new BTItem("Weapon_Autocannon_LB10X_2-Western", ShopItemType.Weapon, 1),
		new BTItem("Weapon_Autocannon_LB20X_2-Shengli_Arms", ShopItemType.Weapon, 1),
		new BTItem("Weapon_Autocannon_UAC2_2-Imperator", ShopItemType.Weapon, 3),
		new BTItem("Weapon_Autocannon_UAC5_2-Mydron", ShopItemType.Weapon, 2),
		new BTItem("Weapon_Autocannon_UAC10_2-Federated", ShopItemType.Weapon, 1),
		new BTItem("Weapon_Autocannon_UAC20_2-Kali_Yama", ShopItemType.Weapon, 1),
	};

	private static readonly BTItem[] SUPPORT_WEAPONS = {
		new BTItem("Weapon_Flamer_Flamer_2-Olympus", ShopItemType.Weapon, 4),
		new BTItem("Weapon_Laser_SmallLaserER_2-BlazeFire", ShopItemType.Weapon, 2),
		new BTItem("Weapon_Laser_SmallLaserPulse_2-Magna200P", ShopItemType.Weapon, 2),
		new BTItem("Weapon_Laser_SmallLaser_3-Intek", ShopItemType.Weapon, 3),
		new BTItem("Weapon_MachineGun_MachineGun_2-Brigadier", ShopItemType.Weapon, 2),
		new BTItem("Weapon_MachineGun_MachineGun_2-VMI", ShopItemType.Weapon, 2),
		new BTItem("Weapon_COIL_COIL-S_0-STOCK", ShopItemType.Weapon, 1),
	};

	private static readonly BTItem[] MISC_WEAPONS = {
		new BTItem("Weapon_COIL_COIL-L_0-STOCK", ShopItemType.Weapon, 1),
		new BTItem("Weapon_COIL_COIL-M_0-STOCK", ShopItemType.Weapon, 2),
		new BTItem("Weapon_Inferno_Inferno2_2-Marklin_Mini", ShopItemType.Weapon, 3),
		new BTItem("Weapon_Narc_Standard_2-Kali_Yama", ShopItemType.Weapon, 2),
		new BTItem("Weapon_TAG_Standard_2-Ceres_Arms", ShopItemType.Weapon, 3),
		new BTItem("Gear_Mortar_MechMortar", ShopItemType.Upgrade, 1),
	};

	private static readonly BTItem[] MELEE_EQUIPMENT = {
		new BTItem("Gear_Actuator_Coventry_Alpha", ShopItemType.Upgrade, 1), // dmg, 1T
		new BTItem("Gear_Actuator_Coventry_X55-Standard", ShopItemType.Upgrade, 3),
		new BTItem("Gear_Actuator_Coventry_X65-Standard", ShopItemType.Upgrade, 3), // dmg, 0T
		new BTItem("Gear_Actuator_Friedhof_Cronos", ShopItemType.Upgrade, 2), //stb, 1T
		new BTItem("Gear_Actuator_Friedhof_Perseus", ShopItemType.Upgrade, 4),
		new BTItem("Gear_Actuator_Friedhof_Theseus", ShopItemType.Upgrade, 4), //stb, 0T
		new BTItem("Gear_Actuator_Pitban_Jackrabbit", ShopItemType.Upgrade, 2),
		new BTItem("Gear_Actuator_Pitban_Kangaroo", ShopItemType.Upgrade, 2),
		new BTItem("Gear_Actuator_Pitban_Wallaby", ShopItemType.Upgrade, 2), //-dfa self dmg
		new BTItem("Gear_Actuator_Rawlings_Omega", ShopItemType.Upgrade, 2), //dfa dmg
	};

	private static readonly BTItem[] COOLING_EQUIPMENT = {
		new BTItem("Gear_HeatSink_Generic_Double", ShopItemType.HeatSink, 3),
		new BTItem("Gear_HeatSink_Generic_Thermal-Exchanger-I", ShopItemType.HeatSink, 2),
		new BTItem("Gear_HeatSink_Generic_Thermal-Exchanger-II", ShopItemType.HeatSink, 2),
		new BTItem("Gear_HeatSink_Generic_Thermal-Exchanger-III", ShopItemType.HeatSink, 1),
		new BTItem("Gear_HeatSink_Generic_Standard-Bank", ShopItemType.HeatSink, 3),
		new BTItem("Gear_HeatSink_Generic_Improved-Bank", ShopItemType.HeatSink, 2),
		new BTItem("Gear_HeatSink_Generic_Bulk-Bank", ShopItemType.HeatSink, 2),
	};

	private static readonly BTItem[] MISC_EQUIPMENT = {
		new BTItem("Gear_Cockpit_Ceres_Metals_Hardened", ShopItemType.Upgrade, 2), // injury resist
		new BTItem("Gear_Cockpit_Majesty_M_M_MagestrixAlpha", ShopItemType.Upgrade, 3), // view dist
		new BTItem("Gear_Cockpit_StarCorps_Dalban", ShopItemType.Upgrade, 2), // resolve
		new BTItem("Gear_Gyro_Coventry_Mark-95", ShopItemType.Upgrade, 2), // melee acc
		new BTItem("Gear_Gyro_Friedhof_Sparrow", ShopItemType.Upgrade, 1), // hit def
		new BTItem("Gear_Gyro_Hermes_Equilibrium", ShopItemType.Upgrade, 1), // stb def
		new BTItem("Gear_TargetingTrackingSystem_Hartford_S2000", ShopItemType.Upgrade, 2), // missile acc
		new BTItem("Gear_TargetingTrackingSystem_Kallon_Lock-On", ShopItemType.Upgrade, 2), // ballistic acc
		new BTItem("Gear_TargetingTrackingSystem_RCA_InstaTrac-XII", ShopItemType.Upgrade, 2), // energy acc
		new BTItem("Gear_Sensor_Prototype_ActiveProbe", ShopItemType.Upgrade, 1),
		new BTItem("Gear_Sensor_Prototype_ECM", ShopItemType.Upgrade, 1),
	};

	public static IReadOnlyDictionary<long, BTItem[]> CACHE_UNLOCKS_BY_AP_ID = new Dictionary<long, BTItem[]> {
		{ ItemsHandler.ENERGY_WEAPON_CACHE_ID, ENERGY_WEAPONS },
		{ ItemsHandler.MISSILE_WEAPON_CACHE_ID, MISSILE_WEAPONS },
		{ ItemsHandler.BALLISTIC_WEAPON_CACHE_ID, BALLISTIC_WEAPONS },
		{ ItemsHandler.SUPPORT_WEAPON_CACHE_ID, SUPPORT_WEAPONS },
		{ ItemsHandler.MISC_WEAPON_CACHE_ID, MISC_WEAPONS },
		{ ItemsHandler.MELEE_EQUIPMENT_CACHE_ID, MELEE_EQUIPMENT },
		{ ItemsHandler.COOLING_EQUIPMENT_CACHE_ID, COOLING_EQUIPMENT },
		{ ItemsHandler.MISC_EQUIPMENT_CACHE_ID, MISC_EQUIPMENT }
	};

	public const int DIFFERENT_ITEMS_PER_CACHE = 2;

#if DEBUG
	[HarmonyPatch(typeof(MainMenu), nameof(MainMenu.Init))]
	[HarmonyPostfix]
	public static void VerifyAllIdsExist() {
		bool foundAnIssue = false;

		foreach (KeyValuePair<long, BTItem[]> kvp in CACHE_UNLOCKS_BY_AP_ID) {
			Main.Log.Log($"Verifying existence of {kvp.Value.Length} ids for AP id {kvp.Key}");

			foreach (BTItem item in kvp.Value) {
				BattleTechResourceType resourceType = (BattleTechResourceType)(-1);
				switch (item.type) {
					case ShopItemType.Mech:
					case ShopItemType.MechPart:
						resourceType = BattleTechResourceType.MechDef;
						break;
					case ShopItemType.Weapon:
						resourceType = BattleTechResourceType.WeaponDef;
						break;
					case ShopItemType.HeatSink:
						resourceType = BattleTechResourceType.HeatSinkDef;
						break;
					case ShopItemType.Upgrade:
						resourceType = BattleTechResourceType.UpgradeDef;
						break;
					default:
						Main.Log.LogError($"Unknown shop item type {item.type} for id {item.id}");
						break;
				}

				if (UnityGameInstance.BattleTechGame.DataManager.ResourceLocator.EntryByID(item.id, resourceType) == null) {
					foundAnIssue = true;
					Main.Log.LogError($"No version manifest entry found for {resourceType} {item.id}");
				}
			}
		}

		if (foundAnIssue)
			throw new System.Exception("One or more BT ids does not exist. See above logs.");

		Main.Log.Log($"Verification complete");
	}
#endif
}
