using Archipelago.MultiClient.Net.Models;
using Archipelago.Newtonsoft.Json;
using System;

namespace BattleTechArchipelago;

[JsonObject(MemberSerialization.OptIn)]
public class IndexedItemInfo : IEquatable<IndexedItemInfo> {
	// Index of the item in the order that they were sent to this client.
	// This is the only unique identifier that can prevent re-awarding the same item multiple times.
	[JsonProperty]
	public readonly int index;

	// Don't need everything from ItemInfo
	[JsonProperty]
	public readonly string locationDisplayName;

	[JsonProperty]
	public readonly string locationGame;

	[JsonProperty]
	public readonly int playerSlot;

	[JsonProperty]
	public readonly long itemId;

	[JsonProperty]
	public readonly string itemDisplayName;

	public IndexedItemInfo() {
		index = -1;
	}

	public IndexedItemInfo(ItemInfo item, int index) {
		this.index = index;
		locationDisplayName = item.LocationDisplayName;
		locationGame = item.LocationGame;
		playerSlot = item.Player.Slot;
		itemId = item.ItemId;
		itemDisplayName = item.ItemDisplayName;
	}

	public bool Equals(IndexedItemInfo other) {
		return index == other.index;
	}
}
