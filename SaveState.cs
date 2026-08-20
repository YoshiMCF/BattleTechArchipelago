using System;
using System.Collections.Generic;
using Archipelago.Newtonsoft.Json;
using BattleTech;
using BattleTech.Serialization;
using BattleTech.Save;
using BattleTech.Save.Test;
using HarmonyLib;

namespace BattleTechArchipelago;

[HarmonyPatch]
[JsonObject(MemberSerialization.OptIn)]
public class SaveState {

	static readonly string NAME = nameof(BattleTechArchipelago);

	[JsonProperty]
	public string serverUri;
	[JsonProperty]
	public string username;
	[JsonProperty]
	public string password;
	// TODO update editorconfig
	[JsonProperty]
	public List<string> processedItems = new List<string>();
	[JsonProperty]
	public List<long> passedChecks = new List<long>();

	[HarmonyPatch(typeof(SimGameState), nameof(SimGameState.Dehydrate))]
	[HarmonyPrefix]
	static void Dehydrate(SimGameState __instance, SerializableReferenceContainer references) {
		Main.Log.LogDebug("Saving");
		SaveState saveState = new SaveState();
		ArchipelagoBridge.WriteSaveState(saveState);

		// Adding to references would cause a null deref deep in serialization code.

		string json = null;
		try {
			json = JsonConvert.SerializeObject(saveState);
		} catch (Exception e) {
			Main.Log.LogException($"Failed to convert {saveState} to json", e);
			return;
		}
		Main.Log.Log($"Saving {json}");

		Statistic stat = __instance.CompanyStats.GetStatistic(NAME);
		if (stat == null)
			__instance.CompanyStats.AddStatistic<string>(NAME, json);
		else
			stat.SetValue(json);

		Main.Log.LogDebug("Save complete");
	}

	[HarmonyPatch(typeof(SimGameState), nameof(SimGameState.Rehydrate))]
	[HarmonyPostfix]
	static void Rehydrate(SimGameState __instance, GameInstanceSave gameInstanceSave) {
		Main.Log.LogDebug("Loading");

		Statistic stat = __instance.CompanyStats.GetStatistic(NAME);
		string json = stat?.Value<string>();
		if (string.IsNullOrEmpty(json)) {
			Main.Log.LogWarning("No save data found");
			return;
		}

#if DEBUG
		Main.Log.LogDebug($"Deserializing {json}"); // This will print the password to the log
#endif
		SaveState saveState = null;
		try {
			saveState = JsonConvert.DeserializeObject<SaveState>(json);
		} catch (Exception e) {
			Main.Log.LogException($"Failed to deserialize {json}", e);
			return;
		}
		Main.Log.Log($"Deserialized {saveState}");

		ArchipelagoBridge.ReadSaveState(saveState);

		Main.Log.LogDebug("Load complete");
	}

	public override string ToString() {
		string pwStr = (password == null || password.Length == 0) ? "unset" : "REDACTED";
		string itemsStr = processedItems.Join();
		string checksStr = passedChecks.Join();
		return $"serverUri=[{serverUri}], username=[{username}], password=[{pwStr}],\nitems=[{itemsStr}],\nchecks=[{checksStr}]";
	}
}
