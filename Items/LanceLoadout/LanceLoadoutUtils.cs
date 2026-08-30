using BattleTech.Framework;
using BattleTech.UI;

namespace BattleTechArchipelago;

public class LanceLoadoutUtils {

	public static LanceLoadoutUtils instance { get => ArchipelagoBridge.itemsHandler?.lanceLoadoutUtils; }

	public int maxLanceTonnage;
	public int[] maxMechTonnageBySlot = new int[Constants.MECHS_PER_LANCE];

	// First, LanceConfiguratorPanel.SetData() is called with a LanceConfiguration.
	// That calls each LanceLoadoutSlot.SetData() but always passes in bool locked=false, even when a slot should be locked
	// Then after an async call to load pilots, it calls each LanceLoadoutSlot.SetData() and LanceConfiguratorPanel.ValidateLanceTonnage()
	// So this needs to keep track of if the lance really does have any locked slots starting with that initial call to LanceConfiguratorPanel.SetData()
	public bool lanceHasLockedSlots = false;

	public LanceLoadoutUtils() {
	}

	public void SetupInitialState() {
		maxLanceTonnage = ArchipelagoBridge.GetLanceTonnageData().min;
		for (int i = 0; i < Constants.MECHS_PER_LANCE; ++i) {
			maxMechTonnageBySlot[i] = ArchipelagoBridge.GetMechSlotTonnageData(i).min;
		}
	}

	public void Save(SaveState saveState) {
		// TODO
	}

	public void Load(SaveState saveState) {
		// TODO
	}

	public void IncreaseMechSlotTonnage(int slot) {
		int prevValue = maxMechTonnageBySlot[slot];

		maxMechTonnageBySlot[slot] += ArchipelagoBridge.GetMechSlotTonnageData(slot).increment;

		Main.Log.Log($"Max mech tonnage for slot {slot} increased from {prevValue} to {maxMechTonnageBySlot[slot]}");
	}

	public void IncreaseLanceTonnage() {
		int prevValue = maxLanceTonnage;

		maxLanceTonnage += ArchipelagoBridge.GetLanceTonnageData().increment;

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
