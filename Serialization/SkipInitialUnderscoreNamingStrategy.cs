using Archipelago.Newtonsoft.Json.Serialization;

namespace BattleTechArchipelago;

// Remove leading underscores so property names and access modifiers can be changed without messing up save files
public class SkipInitialUnderscoreNamingStrategy : DefaultNamingStrategy {
	protected override string ResolvePropertyName(string name) {
		return name.StartsWith("_") ? name.Substring(1) : name;
	}
}
