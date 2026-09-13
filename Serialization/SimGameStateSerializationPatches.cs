
using Archipelago.Newtonsoft.Json;
using Archipelago.Newtonsoft.Json.Serialization;
using BattleTech;
using BattleTech.Save;
using BattleTech.Save.Test;
using HarmonyLib;
using System;

namespace BattleTechArchipelago;

[HarmonyPatch]
public static class SimGameStateSerializationPatches {
	public static readonly string STAT_NAME = nameof(BattleTechArchipelago);
	private static readonly JsonSerializerSettings JSON_SETTINGS;
	private static readonly JsonSerializerSettings REDACTED_JSON_SETTINGS;

	static SimGameStateSerializationPatches() {
		// https://www.newtonsoft.com/json/help/html/NamingStrategySkipSpecifiedNames.htm
		DefaultContractResolver contractResolver = new DefaultContractResolver {
			NamingStrategy = new SkipInitialUnderscoreNamingStrategy(),
		};
		JSON_SETTINGS = new JsonSerializerSettings {
			ContractResolver = contractResolver
		};

		RedactPasswordContractResolver redactContractResolver = new RedactPasswordContractResolver() {
			NamingStrategy = new SkipInitialUnderscoreNamingStrategy(),
		};
		REDACTED_JSON_SETTINGS = new JsonSerializerSettings {
			ContractResolver = redactContractResolver
		};
	}

	[HarmonyPatch(typeof(SimGameState), nameof(SimGameState.Dehydrate))]
	[HarmonyPrefix]
	static void Dehydrate(SimGameState __instance, SerializableReferenceContainer references) {
		Main.Log.LogDebug("Saving");

		// Adding to references would cause a null deref deep in serialization code.

		string json, redactedJson = null;
		try {
			json = JsonConvert.SerializeObject(ArchipelagoBridge.instance, JSON_SETTINGS);
			redactedJson = JsonConvert.SerializeObject(ArchipelagoBridge.instance, REDACTED_JSON_SETTINGS);
		} catch (Exception e) {
			Main.Log.LogException($"Failed to convert ArchipelagoBridge to json", e);
			return;
		}
		Main.Log.Log($"Saving {redactedJson}");

		Statistic stat = __instance.CompanyStats.GetStatistic(STAT_NAME);
		if (stat == null)
			__instance.CompanyStats.AddStatistic<string>(STAT_NAME, json);
		else
			stat.SetValue(json);

		Main.Log.LogDebug("Save complete");
	}

	[HarmonyPatch(typeof(SimGameState), nameof(SimGameState.Rehydrate))]
	[HarmonyPostfix]
	static void Rehydrate(SimGameState __instance, GameInstanceSave gameInstanceSave) {
		Main.Log.LogDebug("Loading");

		Statistic stat = __instance.CompanyStats.GetStatistic(STAT_NAME);
		string json = stat?.Value<string>();
		if (string.IsNullOrEmpty(json)) {
			Main.Log.LogWarning("No save data found");
			return;
		}

		ArchipelagoBridge bridge = ArchipelagoBridge.Create();

		try {
			JsonConvert.PopulateObject(json, bridge, JSON_SETTINGS);
		} catch (Exception e) {
			Main.Log.LogException($"Failed to deserialize {json}", e);
			return;
		}

#if DEBUG // This will print the password to the log
		Main.Log.Log($"Deserialized {json}");
#else
		string redactedJson = null;
		try {
			redactedJson = JsonConvert.SerializeObject(bridge, REDACTED_JSON_SETTINGS);
		} catch (Exception e) {
			Main.Log.LogException($"Failed to convert ArchipelagoBridge to redacted json", e);
		}
		Main.Log.Log($"Deserialized {redactedJson}");
#endif

		bridge.OnDeserializationComplete();

		Main.Log.LogDebug("Load complete");
	}
}
