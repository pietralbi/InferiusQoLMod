#nullable disable
using System;
using HarmonyLib;

namespace InferiusQoL.Features.InventoryStacking.Patches;

[HarmonyPatch(typeof(Inventory), "AddOrSwap", new Type[]
{
	typeof(InventoryItem),
	typeof(InventoryItem)
})]
internal static class Inventory_AddOrSwap_Item_MergeAfterMove_Patch
{
	[HarmonyPrefix]
	private static bool Prefix(InventoryItem itemA, InventoryItem itemB, ref bool __result)
	{
		IItemsContainer destination = itemB?.container;
		if (PartialTransferOne.TryStartTo(itemA, destination))
		{
			__result = true;
			return false;
		}
		return true;
	}

	[HarmonyPostfix]
	private static void Postfix(InventoryItem itemA, ref bool __result)
	{
		InventorySwapPatchHelper.TryMergeMovedItem(__result, itemA);
	}
}
