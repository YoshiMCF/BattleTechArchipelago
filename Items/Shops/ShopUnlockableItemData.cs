using BattleTech;
using BattleTech.Data;
using BattleTech.UI;
using HarmonyLib;
using System.Collections.Generic;
using UnityEngine.Assertions;

namespace BattleTechArchipelago;

// ShopDefs and ItemCollectionDefs are awkward and overkill for my purposes.
[HarmonyPatch]
public static class ShopUnlockableItemData {
	public readonly record struct BTIdAndType(string id, ShopItemType type);
	private static readonly BTIdAndType[] LIGHT_MECH_IDS = {
		new BTIdAndType("mechdef_commando_COM-1B", ShopItemType.Mech),
		new BTIdAndType("mechdef_commando_COM-2D", ShopItemType.Mech),
		new BTIdAndType("mechdef_firestarter_FS9-H", ShopItemType.Mech),
		new BTIdAndType("mechdef_jenner_JR7-D", ShopItemType.Mech),
		new BTIdAndType("mechdef_locust_LCT-1E", ShopItemType.Mech),
		new BTIdAndType("mechdef_locust_LCT-1M", ShopItemType.Mech),
		new BTIdAndType("mechdef_locust_LCT-1S", ShopItemType.Mech),
		new BTIdAndType("mechdef_locust_LCT-1V", ShopItemType.Mech),
		new BTIdAndType("mechdef_panther_PNT-9R", ShopItemType.Mech),
		new BTIdAndType("mechdef_spider_SDR-5K", ShopItemType.Mech),
		new BTIdAndType("mechdef_spider_SDR-5V", ShopItemType.Mech),
		new BTIdAndType("mechdef_urbanmech_UM-R60", ShopItemType.Mech),
		new BTIdAndType("mechdef_urbanmech_UM-R60L", ShopItemType.Mech),
		new BTIdAndType("mechdef_urbanmech_UM-R90", ShopItemType.Mech),
		new BTIdAndType("mechdef_flea_FLE-15", ShopItemType.Mech),
		new BTIdAndType("mechdef_flea_FLE-4", ShopItemType.Mech),
		new BTIdAndType("mechdef_javelin_JVN-10A", ShopItemType.Mech),
		new BTIdAndType("mechdef_javelin_JVN-10F", ShopItemType.Mech),
		new BTIdAndType("mechdef_javelin_JVN-10N", ShopItemType.Mech),
		new BTIdAndType("mechdef_raven_RVN-1X", ShopItemType.Mech),
		new BTIdAndType("mechdef_raven_RVN-3X", ShopItemType.Mech),
	};

	private static readonly BTIdAndType[] MEDIUM_MECH_IDS = {
		new BTIdAndType("mechdef_blackjack_BJ-1", ShopItemType.Mech),
		new BTIdAndType("mechdef_blackjack_BJ-1DB", ShopItemType.Mech),
		new BTIdAndType("mechdef_centurion_CN9-A", ShopItemType.Mech),
		new BTIdAndType("mechdef_centurion_CN9-AL", ShopItemType.Mech),
		new BTIdAndType("mechdef_cicada_CDA-2A", ShopItemType.Mech),
		new BTIdAndType("mechdef_cicada_CDA-3C", ShopItemType.Mech),
		new BTIdAndType("mechdef_enforcer_ENF-4R", ShopItemType.Mech),
		new BTIdAndType("mechdef_griffin_GRF-1N", ShopItemType.Mech),
		new BTIdAndType("mechdef_griffin_GRF-1S", ShopItemType.Mech),
		new BTIdAndType("mechdef_hunchback_HBK-4G", ShopItemType.Mech),
		new BTIdAndType("mechdef_hunchback_HBK-4P", ShopItemType.Mech),
		new BTIdAndType("mechdef_kintaro_KTO-18", ShopItemType.Mech),
		new BTIdAndType("mechdef_shadowhawk_SHD-2D", ShopItemType.Mech),
		new BTIdAndType("mechdef_shadowhawk_SHD-2H", ShopItemType.Mech),
		new BTIdAndType("mechdef_trebuchet_TBT-5N", ShopItemType.Mech),
		new BTIdAndType("mechdef_trebuchet_TBT-7K", ShopItemType.Mech),
		new BTIdAndType("mechdef_vindicator_VND-1AA", ShopItemType.Mech),
		new BTIdAndType("mechdef_vindicator_VND-1R", ShopItemType.Mech),
		new BTIdAndType("mechdef_wolverine_WVR-6K", ShopItemType.Mech),
		new BTIdAndType("mechdef_wolverine_WVR-6R", ShopItemType.Mech),
		new BTIdAndType("mechdef_crab_CRB-27", ShopItemType.Mech),
		new BTIdAndType("mechdef_hatchetman_HCT-3F", ShopItemType.Mech),
		new BTIdAndType("mechdef_hatchetman_HCT-3X", ShopItemType.Mech),
		new BTIdAndType("mechdef_assassin_ASN-101", ShopItemType.Mech),
		new BTIdAndType("mechdef_assassin_ASN-21", ShopItemType.Mech),
		new BTIdAndType("mechdef_phoenixhawk_PXH-1", ShopItemType.Mech),
		new BTIdAndType("mechdef_phoenixhawk_PXH-1K", ShopItemType.Mech),
		new BTIdAndType("mechdef_vulcan_VL-2T", ShopItemType.Mech),
		new BTIdAndType("mechdef_vulcan_VL-5T", ShopItemType.Mech),
		new BTIdAndType("mechdef_crab_BSC-27_fp_gladiator", ShopItemType.Mech),
	};

	private static readonly BTIdAndType[] HEAVY_MECH_IDS = {
		new BTIdAndType("mechdef_blackknight_BL-6-KNT", ShopItemType.Mech),
		new BTIdAndType("mechdef_cataphract_CTF-1X", ShopItemType.Mech),
		new BTIdAndType("mechdef_catapult_CPLT-C1", ShopItemType.Mech),
		new BTIdAndType("mechdef_catapult_CPLT-C4", ShopItemType.Mech),
		new BTIdAndType("mechdef_catapult_CPLT-K2", ShopItemType.Mech),
		new BTIdAndType("mechdef_dragon_DRG-1N", ShopItemType.Mech),
		new BTIdAndType("mechdef_granddragon_DRG-1G", ShopItemType.Mech),
		new BTIdAndType("mechdef_grasshopper_GHR-5H", ShopItemType.Mech),
		new BTIdAndType("mechdef_jagermech_JM6-A", ShopItemType.Mech),
		new BTIdAndType("mechdef_jagermech_JM6-S", ShopItemType.Mech),
		new BTIdAndType("mechdef_marauder_MAD-3D", ShopItemType.Mech),
		new BTIdAndType("mechdef_marauder_MAD-3R", ShopItemType.Mech),
		new BTIdAndType("mechdef_orion_ON1-K", ShopItemType.Mech),
		new BTIdAndType("mechdef_orion_ON1-V", ShopItemType.Mech),
		new BTIdAndType("mechdef_quickdraw_QKD-4G", ShopItemType.Mech),
		new BTIdAndType("mechdef_quickdraw_QKD-5A", ShopItemType.Mech),
		new BTIdAndType("mechdef_thunderbolt_TDR-5S", ShopItemType.Mech),
		new BTIdAndType("mechdef_thunderbolt_TDR-5SE", ShopItemType.Mech),
		new BTIdAndType("mechdef_thunderbolt_TDR-5SS", ShopItemType.Mech),
		new BTIdAndType("mechdef_warhammer_WHM-6D", ShopItemType.Mech),
		new BTIdAndType("mechdef_warhammer_WHM-6R", ShopItemType.Mech),
		new BTIdAndType("mechdef_archer_ARC-2R", ShopItemType.Mech),
		new BTIdAndType("mechdef_archer_ARC-2S", ShopItemType.Mech),
		new BTIdAndType("mechdef_rifleman_RFL-3C", ShopItemType.Mech),
		new BTIdAndType("mechdef_rifleman_RFL-3N", ShopItemType.Mech),
		new BTIdAndType("mechdef_rifleman_RFL-4D", ShopItemType.Mech),
		new BTIdAndType("mechdef_cataphract_CTF-0X", ShopItemType.Mech),
	};

	private static readonly BTIdAndType[] ASSAULT_MECH_IDS = {
		new BTIdAndType("mechdef_atlas_AS7-D", ShopItemType.Mech),
		new BTIdAndType("mechdef_awesome_AWS-8Q", ShopItemType.Mech),
		new BTIdAndType("mechdef_awesome_AWS-8T", ShopItemType.Mech),
		new BTIdAndType("mechdef_banshee_BNC-3E", ShopItemType.Mech),
		new BTIdAndType("mechdef_banshee_BNC-3M", ShopItemType.Mech),
		new BTIdAndType("mechdef_banshee_BNC-3S", ShopItemType.Mech),
		new BTIdAndType("mechdef_battlemaster_BLR-1G", ShopItemType.Mech),
		new BTIdAndType("mechdef_battlemaster_BLR-1S", ShopItemType.Mech),
		new BTIdAndType("mechdef_highlander_HGN-733", ShopItemType.Mech),
		new BTIdAndType("mechdef_highlander_HGN-733P", ShopItemType.Mech),
		new BTIdAndType("mechdef_kingcrab_KGC-0000", ShopItemType.Mech),
		new BTIdAndType("mechdef_stalker_STK-3F", ShopItemType.Mech),
		new BTIdAndType("mechdef_victor_VTR-9B", ShopItemType.Mech),
		new BTIdAndType("mechdef_victor_VTR-9S", ShopItemType.Mech),
		new BTIdAndType("mechdef_zeus_ZEU-6S", ShopItemType.Mech),
		new BTIdAndType("mechdef_zeus_ZEU-6T", ShopItemType.Mech),
		new BTIdAndType("mechdef_cyclops_CP-10-HQ", ShopItemType.Mech),
		new BTIdAndType("mechdef_cyclops_CP-10-Q", ShopItemType.Mech),
		new BTIdAndType("mechdef_cyclops_CP-10-Z", ShopItemType.Mech),
		new BTIdAndType("mechdef_annihilator_ANH-1A", ShopItemType.Mech),
	};

	private static readonly BTIdAndType[] ROYAL_MECH_IDS = {
		new BTIdAndType("mechdef_atlas_AS7-D-HT", ShopItemType.Mech),
		new BTIdAndType("mechdef_battlemaster_BLR-1GB", ShopItemType.Mech),
		new BTIdAndType("mechdef_blackknight_BL-6b-KNT", ShopItemType.Mech),
		new BTIdAndType("mechdef_griffin_GRF-4N", ShopItemType.Mech),
		new BTIdAndType("mechdef_highlander_HGN-732b", ShopItemType.Mech),
		new BTIdAndType("mechdef_marauder_MAD-2R", ShopItemType.Mech),
		new BTIdAndType("mechdef_warhammer_WHM-7A", ShopItemType.Mech),
		new BTIdAndType("mechdef_zeus_ZEU-5T", ShopItemType.Mech),
		new BTIdAndType("mechdef_crab_CRB-27b", ShopItemType.Mech),
		new BTIdAndType("mechdef_bullshark_BSK-M3", ShopItemType.Mech),
		new BTIdAndType("mechdef_bullshark_BSK-MAZ", ShopItemType.Mech),
		new BTIdAndType("mechdef_phoenixhawk_PXH-1b", ShopItemType.Mech),
	};

	private static readonly BTIdAndType[] ENERGY_WEAPON_IDS = {
		new BTIdAndType("Weapon_Laser_MediumLaser_2-Magna", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Laser_MediumLaser_3-Diverse_Optics", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Laser_MediumLaserPulse_2-Magna400P", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Laser_MediumLaserER_2-BrightBloom", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Laser_LargeLaser_3-Magna", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Laser_LargeLaserPulse_2-Exostar", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Laser_LargeLaserER_2-BlazeFire", ShopItemType.Weapon),
		new BTIdAndType("Weapon_PPC_PPC_2-Ceres_Arms" /*stb*/, ShopItemType.Weapon),
		new BTIdAndType("Weapon_PPC_PPC_2-Donal" /*dmg*/, ShopItemType.Weapon),
		new BTIdAndType("Weapon_PPC_PPC_2-Tiegart" /*acc*/, ShopItemType.Weapon),
		new BTIdAndType("Weapon_PPC_PPCER_2-TiegartMagnum", ShopItemType.Weapon),
		new BTIdAndType("Weapon_PPC_PPCSnub_2-Ceres_Arms", ShopItemType.Weapon),
		new BTIdAndType("Weapon_PPC_PPCSnub_2-Donal", ShopItemType.Weapon),
		new BTIdAndType("Weapon_PPC_PPCSnub_2-Magna", ShopItemType.Weapon),
	};

	private static readonly BTIdAndType[] MISSILE_WEAPON_IDS = {
		new BTIdAndType("Weapon_SRM_SRM2_3-Valiant", ShopItemType.Weapon),
		new BTIdAndType("Weapon_SRM_SRM4_3-Valiant", ShopItemType.Weapon),
		new BTIdAndType("Weapon_SRM_SRM6_3-Valiant", ShopItemType.Weapon),
		new BTIdAndType("Weapon_LRM_LRM5_2-Telos", ShopItemType.Weapon),
		new BTIdAndType("Weapon_LRM_LRM10_2-Telos", ShopItemType.Weapon),
		new BTIdAndType("Weapon_LRM_LRM15_2-Telos", ShopItemType.Weapon),
		new BTIdAndType("Weapon_LRM_LRM20_2-Telos", ShopItemType.Weapon), // dmg 
		new BTIdAndType("Weapon_LRM_LRM10_3-Zeus", ShopItemType.Weapon),
		new BTIdAndType("Weapon_LRM_LRM15_3-Zeus", ShopItemType.Weapon),
		new BTIdAndType("Weapon_LRM_LRM20_3-Zeus", ShopItemType.Weapon),
		new BTIdAndType("Weapon_LRM_LRM5_3-Zeus", ShopItemType.Weapon),
	};

	// https://battletech.fandom.com/wiki/Ballistic_weapons
	private static readonly BTIdAndType[] BALLISTIC_WEAPON_IDS = {
		new BTIdAndType("Weapon_Autocannon_AC2_2-Kali_Yama", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Autocannon_AC5_2-Kali_Yama", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Autocannon_AC10_2-Kali_Yama", ShopItemType.Weapon), // dmg 
		new BTIdAndType("Weapon_Autocannon_AC2_3-Imperator", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Autocannon_AC5_3-Mydron", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Autocannon_AC10_3-Federated", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Autocannon_AC20_3-Kali_Yama", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Gauss_Gauss_2-M9", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Autocannon_LB2X_2-Defiance", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Autocannon_LB5X_2-GM", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Autocannon_LB10X_2-Western", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Autocannon_LB20X_2-Shengli_Arms", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Autocannon_UAC2_2-Imperator", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Autocannon_UAC5_2-Mydron", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Autocannon_UAC10_2-Federated", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Autocannon_UAC20_2-Kali_Yama", ShopItemType.Weapon),
	};

	private static readonly BTIdAndType[] SUPPORT_WEAPON_IDS = {
		new BTIdAndType("Weapon_Flamer_Flamer_2-Olympus", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Laser_SmallLaserER_2-BlazeFire", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Laser_SmallLaserPulse_2-Magna200P", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Laser_SmallLaser_3-Intek", ShopItemType.Weapon),
		new BTIdAndType("Weapon_MachineGun_MachineGun_2-Brigadier", ShopItemType.Weapon),
		new BTIdAndType("Weapon_MachineGun_MachineGun_2-VMI", ShopItemType.Weapon),
		new BTIdAndType("Weapon_COIL_COIL-S_0-STOCK", ShopItemType.Weapon),
	};

	private static readonly BTIdAndType[] MISC_WEAPON_IDS = {
		new BTIdAndType("Weapon_COIL_COIL-L_0-STOCK", ShopItemType.Weapon),
		new BTIdAndType("Weapon_COIL_COIL-M_0-STOCK", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Inferno_Inferno2_2-Marklin_Mini", ShopItemType.Weapon),
		new BTIdAndType("Weapon_Narc_Standard_2-Kali_Yama", ShopItemType.Weapon),
		new BTIdAndType("Weapon_TAG_Standard_2-Ceres_Arms", ShopItemType.Weapon),
		new BTIdAndType("Gear_Mortar_MechMortar", ShopItemType.Upgrade),
	};

	// TODO don't want all of these
	private static readonly BTIdAndType[] MELEE_EQUIPMENT_IDS = {
		new BTIdAndType("Gear_Actuator_Coventry_Alpha", ShopItemType.Upgrade), // dmg, 1T
		new BTIdAndType("Gear_Actuator_Coventry_X55-Standard", ShopItemType.Upgrade),
		new BTIdAndType("Gear_Actuator_Coventry_X65-Standard", ShopItemType.Upgrade), // dmg, 0T
		new BTIdAndType("Gear_Actuator_Friedhof_Cronos", ShopItemType.Upgrade), //stb, 1T
		new BTIdAndType("Gear_Actuator_Friedhof_Perseus", ShopItemType.Upgrade),
		new BTIdAndType("Gear_Actuator_Friedhof_Theseus", ShopItemType.Upgrade), //stb, 0T
		new BTIdAndType("Gear_Actuator_Pitban_Jackrabbit", ShopItemType.Upgrade),
		new BTIdAndType("Gear_Actuator_Pitban_Kangaroo", ShopItemType.Upgrade),
		new BTIdAndType("Gear_Actuator_Pitban_Wallaby", ShopItemType.Upgrade), //-dfa self dmg
		new BTIdAndType("Gear_Actuator_Rawlings_Omega", ShopItemType.Upgrade), //dfa dmg
	};

	private static readonly BTIdAndType[] COOLING_EQUIPMENT_IDS = {
		new BTIdAndType("Gear_HeatSink_Generic_Double", ShopItemType.HeatSink),
		new BTIdAndType("Gear_HeatSink_Generic_Thermal-Exchanger-I", ShopItemType.HeatSink),
		new BTIdAndType("Gear_HeatSink_Generic_Thermal-Exchanger-II", ShopItemType.HeatSink),
		new BTIdAndType("Gear_HeatSink_Generic_Thermal-Exchanger-III", ShopItemType.HeatSink),
		new BTIdAndType("Gear_HeatSink_Generic_Standard-Bank", ShopItemType.HeatSink),
		new BTIdAndType("Gear_HeatSink_Generic_Improved-Bank", ShopItemType.HeatSink),
		new BTIdAndType("Gear_HeatSink_Generic_Bulk-Bank", ShopItemType.HeatSink),
	};

	private static readonly BTIdAndType[] MISC_EQUIPMENT_IDS = {
		new BTIdAndType("Gear_Cockpit_Ceres_Metals_Hardened", ShopItemType.Upgrade), // injury resist
		new BTIdAndType("Gear_Cockpit_Majesty_M_M_MagestrixAlpha", ShopItemType.Upgrade), // view dist
		new BTIdAndType("Gear_Cockpit_StarCorps_Dalban", ShopItemType.Upgrade), // resolve
		new BTIdAndType("Gear_Gyro_Coventry_Mark-95", ShopItemType.Upgrade), // melee acc
		new BTIdAndType("Gear_Gyro_Friedhof_Sparrow", ShopItemType.Upgrade), // hit def
		new BTIdAndType("Gear_Gyro_Hermes_Equilibrium", ShopItemType.Upgrade), // stb def
		new BTIdAndType("Gear_TargetingTrackingSystem_Hartford_S2000", ShopItemType.Upgrade), // missile acc
		new BTIdAndType("Gear_TargetingTrackingSystem_Kallon_Lock-On", ShopItemType.Upgrade), // ballistic acc
		new BTIdAndType("Gear_TargetingTrackingSystem_RCA_InstaTrac-XII", ShopItemType.Upgrade), // energy acc
		new BTIdAndType("Gear_Sensor_Prototype_ActiveProbe", ShopItemType.Upgrade),
		new BTIdAndType("Gear_Sensor_Prototype_ECM", ShopItemType.Upgrade),
	};

	public record struct BTIdsTypesAndCount(BTIdAndType[] btIdsAndTypes, int count);
	public static IReadOnlyDictionary<long, BTIdsTypesAndCount> SHOP_UNLOCKS_BY_AP_ID = new Dictionary<long, BTIdsTypesAndCount> {
		{ ItemsHandler.LIGHT_MECHS_FOR_SALE, new BTIdsTypesAndCount(LIGHT_MECH_IDS, 2) },
		{ ItemsHandler.MEDIUM_MECHS_FOR_SALE, new BTIdsTypesAndCount(MEDIUM_MECH_IDS, 2) },
		{ ItemsHandler.HEAVY_MECHS_FOR_SALE, new BTIdsTypesAndCount(HEAVY_MECH_IDS, 2) },
		{ ItemsHandler.ASSAULT_MECHS_FOR_SALE, new BTIdsTypesAndCount(ASSAULT_MECH_IDS, 1) },
		{ ItemsHandler.ROYAL_MECHS_FOR_SALE, new BTIdsTypesAndCount(ROYAL_MECH_IDS, 1) },
		{ ItemsHandler.ENERGY_WEAPONS_FOR_SALE, new BTIdsTypesAndCount(ENERGY_WEAPON_IDS, 2) },
		{ ItemsHandler.MISSILE_WEAPONS_FOR_SALE, new BTIdsTypesAndCount(MISSILE_WEAPON_IDS, 2) },
		{ ItemsHandler.BALLISTIC_WEAPONS_FOR_SALE, new BTIdsTypesAndCount(BALLISTIC_WEAPON_IDS, 2) },
		{ ItemsHandler.SUPPORT_WEAPONS_FOR_SALE, new BTIdsTypesAndCount(SUPPORT_WEAPON_IDS, 2) },
		{ ItemsHandler.MISC_WEAPONS_FOR_SALE, new BTIdsTypesAndCount(MISC_WEAPON_IDS, 2) },
		{ ItemsHandler.MELEE_EQUIPMENT_FOR_SALE, new BTIdsTypesAndCount(MELEE_EQUIPMENT_IDS, 2) },
		{ ItemsHandler.COOLING_EQUIPMENT_FOR_SALE, new BTIdsTypesAndCount(COOLING_EQUIPMENT_IDS, 2) },
		{ ItemsHandler.MISC_EQUIPMENT_FOR_SALE, new BTIdsTypesAndCount(MISC_EQUIPMENT_IDS, 2) }
	};

#if DEBUG
	[HarmonyPatch(typeof(MainMenu), nameof(MainMenu.Init))]
	[HarmonyPostfix]
	public static void VerifyAllIdsExist() {
		bool foundAnIssue = false;

		foreach (KeyValuePair<long, BTIdsTypesAndCount> kvp in SHOP_UNLOCKS_BY_AP_ID) {
			Main.Log.Log($"Verifying existence of {kvp.Value.btIdsAndTypes.Length} ids for AP id {kvp.Key}");

			foreach (BTIdAndType id in kvp.Value.btIdsAndTypes) {
				BattleTechResourceType resourceType = (BattleTechResourceType)(-1);
				switch (id.type) {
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
						Main.Log.LogError($"Unknown shop item type {id.type} for id {id.id}");
						break;
				}

				if (UnityGameInstance.BattleTechGame.DataManager.ResourceLocator.EntryByID(id.id, resourceType) == null) {
					foundAnIssue = true;
					Main.Log.LogError($"No version manifest entry found for {resourceType} {id.id}");
				}
			}
		}

		if (foundAnIssue)
			throw new System.Exception("One or more BT ids does not exist. See above logs.");

		Main.Log.Log($"Verification complete");
	}
#endif
}
