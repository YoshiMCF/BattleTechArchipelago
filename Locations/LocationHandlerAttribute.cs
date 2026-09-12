using System;

namespace BattleTechArchipelago;

[AttributeUsage(AttributeTargets.Method)]
public class LocationHandlerAttribute : Attribute {
	public long id1 { get; init; }
	// Story missions have a corresponding event used for Archipelago progression tracking
	public long? id2 { get; init; }

	public LocationHandlerAttribute(long id1) {
		this.id1 = id1;
		this.id2 = null;
	}

	// Attributes can't have an arg of type long? apparently
	public LocationHandlerAttribute(long id1, long id2) {
		this.id1 = id1;
		this.id2 = id2;
	}
}