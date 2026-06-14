#nullable disable
using System;
using HarmonyLib;

namespace InferiusQoL.Features.InventoryStacking.Patches;

[HarmonyPatch(typeof(Inventory), "AddOrSwap", new Type[]
{
	typeof(InventoryItem),
	typeof(IItemsContainer)
})]
internal static class Inventory_AddOrSwap_Container_MergeAfterMove_Patch
{
	[HarmonyPrefix]
	private static bool Prefix(InventoryItem itemA, IItemsContainer containerB, ref bool __result)
	{
		if (PartialTransferOne.TryStartTo(itemA, containerB))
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
