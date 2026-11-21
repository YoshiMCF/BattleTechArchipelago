using Archipelago.Newtonsoft.Json;
using BattleTech.Framework;

namespace BattleTechArchipelago;

public class LanceLoadoutTonnageUtils {

	public static LanceLoadoutTonnageUtils instance { get => ArchipelagoBridge.instance.itemsHandler.lanceLoadoutUtils; }

	// First, LanceConfiguratorPanel.SetData() is called with a LanceConfiguration.
	// That calls each LanceLoadoutSlot.SetData() but always passes in bool locked=false, even when a slot should be locked
	// Then after an async call to load pilots, it calls each LanceLoadoutSlot.SetData() and LanceConfiguratorPanel.ValidateLanceTonnage()
	// So this needs to keep track of if the lance really does have any locked slots starting with that initial call to LanceConfiguratorPanel.SetData()
	public bool lanceHasLockedSlots = false;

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
