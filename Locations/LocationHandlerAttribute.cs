using System;

namespace BattleTechArchipelago;

[AttributeUsage(AttributeTargets.Method)]
public class LocationHandlerAttribute(long id) : Attribute {
	public long id = id;
}