
namespace BattleTechArchipelago;

public static class Constants {
	public const int MECHS_PER_LANCE = 4;
	public const int MAX_MECH_TONNAGE = 100;
	public const int MAX_LANCE_TONNAGE = MAX_MECH_TONNAGE * MECHS_PER_LANCE;

	// Keep in sync with worlds/battletech/data/constants.py
	public const int MECH_TONNAGE_INCREMENT = 10;
	public const int LANCE_TONNAGE_INCREMENT = 10;

	public const long DYNAMIC_IDS_PER_TYPE = 100;

	// Precision Shot and Vigilance
	public const int BASE_RESOLVE_ABILITY_COST_MODIFIER = 10;
	public const int RESOLVE_ABILITY_COST_REDUCTION_PER_ITEM = 5;

	public const float COVER_OR_GUARDED_DAMAGE_REDUCTION = 0.2f;
	public const float DEFAULT_GLANCING_DAMAGE_MULTIPLIER = 0.6f;
	public const float DEFAULT_INEFFECTIVE_DAMAGE_MULTIPLIER = 0.4f;
	public const float BASE_BULWARK_DAMAGE_REDUCTION = 0.1f;
	public const float ADDITIONAL_BULWARK_DAMAGE_REDUCTION_PER_ITEM = 0.05f;

	public const int BASE_COOLANT_VENT_HEAT_REDUCTION = 30;
	public const int ADDITIONAL_COOLANT_VENT_HEAT_REDOUCTION_PER_ITEM = 10;

	public const int DEFAULT_SENSOR_LOCK_IMPAIRED_STACKS = 2;
	public const int DEFAULT_SENSOR_LOCK_PIPS_STRIPPED = 2;

	public const float MIN_AMMO_CAPACITY_MULTIPLIER = 0.5f;
	public const float AMMO_CAPACITY_MULTIPLIER_PER_UPGRADE = 0.25f;
}
