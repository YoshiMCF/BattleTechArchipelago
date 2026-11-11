
namespace BattleTechArchipelago;

public static class Constants {
	public const int MECHS_PER_LANCE = 4;
	public const int MAX_MECH_TONNAGE = 100;
	public const int MAX_LANCE_TONNAGE = MAX_MECH_TONNAGE * MECHS_PER_LANCE;

	// Keep in sync with worlds/battletech/data/constants.py
	public const int MECH_TONNAGE_INCREMENT = 10;
	public const int LANCE_TONNAGE_INCREMENT = 10;

	public const long DYNAMIC_IDS_PER_TYPE = 100;

	public const float MIN_AMMO_CAPACITY_MULTIPLIER = 0.5f;
	public const float AMMO_CAPACITY_MULTIPLIER_PER_UPGRADE = 0.25f;
}
