using Archipelago.Newtonsoft.Json;
using Archipelago.Newtonsoft.Json.Serialization;
using System;
using System.Collections.Generic;

namespace BattleTechArchipelago;

public class RedactPasswordContractResolver : DefaultContractResolver {

	protected override IList<JsonProperty> CreateProperties(Type type, MemberSerialization memberSerialization) {
		const string PASSWORD_PROPERTY_NAME = nameof(ArchipelagoBridge._password);
		string password_name = PASSWORD_PROPERTY_NAME.StartsWith("_") ? PASSWORD_PROPERTY_NAME.Substring(1) : PASSWORD_PROPERTY_NAME;

		IList<JsonProperty> properties = base.CreateProperties(type, memberSerialization);

		for (int i = properties.Count - 1; i >= 0; --i) {
			JsonProperty property = properties[i];
			if (property.PropertyName == PASSWORD_PROPERTY_NAME || property.PropertyName == password_name)
				properties.RemoveAt(i);
		}

		return properties;
	}

}
