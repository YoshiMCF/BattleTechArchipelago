using Archipelago.Newtonsoft.Json;
using BattleTech.Framework;

namespace BattleTechArchipelago;

[JsonObject(MemberSerialization.OptIn)]
public class LanceLoadoutTonnageUtils {

	public static LanceLoadoutTonnageUtils instance { get => ArchipelagoBridge.instance.itemsHandler.lanceLoadoutUtils; }

	[JsonProperty]
	public int maxLanceTonnage;
	[JsonProperty]
	public int[] maxMechTonnageBySlot = new int[Constants.MECHS_PER_LANCE];

	// First, LanceConfiguratorPanel.SetData() is called with a LanceConfiguration.
	// That calls each LanceLoadoutSlot.SetData() but always passes in bool locked=false, even when a slot should be locked
	// Then after an async call to load pilots, it calls each LanceLoadoutSlot.SetData() and LanceConfiguratorPanel.ValidateLanceTonnage()
	// So this needs to keep track of if the lance really does have any locked slots starting with that initial call to LanceConfiguratorPanel.SetData()
	public bool lanceHasLockedSlots = false;

	public LanceLoadoutTonnageUtils() {
	}

	public void SetupInitialState() {
		maxLanceTonnage = ArchipelagoBridge.instance.GetStartingLanceTonnage();
		for (int i = 0; i < Constants.MECHS_PER_LANCE; ++i)
			maxMechTonnageBySlot[i] = ArchipelagoBridge.instance.GetStartingMechSlotTonnage(i);
	}

	public void IncreaseMechSlotTonnage(int slot) {
		int prevValue = maxMechTonnageBySlot[slot];
		maxMechTonnageBySlot[slot] += Constants.MECH_TONNAGE_INCREMENT;
		Main.Log.Log($"Max mech tonnage for slot {slot} increased from {prevValue} to {maxMechTonnageBySlot[slot]}");
	}

	public void IncreaseLanceTonnage() {
		int prevValue = maxLanceTonnage;
		maxLanceTonnage += Constants.LANCE_TONNAGE_INCREMENT;
		Main.Log.Log($"Max lance tonnage increased from {prevValue} to {maxLanceTonnage}");
	}

	public bool UseArchipelagoTonnageRestrictions(ContractOverride contract) {
		if (contract == null)
			return true;

		// Ignore Archipelago limits if the contract has any limits defined
		if (contract.lanceMinTonnage > 0 || contract.lanceMaxTonnage > 0)
			return false;

		foreach (float slotMinTonnage in contract.mechMinTonnages) {
			if (slotMinTonnage > 0)
				return false;
		}

		foreach (float slotMaxTonnage in contract.mechMaxTonnages) {
			if (slotMaxTonnage > 0)
				return false;
		}

		if (lanceHasLockedSlots)
			return false;

		return true;
	}

}
