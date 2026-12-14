#nullable disable
using HarmonyLib;
using InferiusQoL.UI;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InferiusQoL.Features.InventoryStacking.Patches;

[HarmonyPatch(typeof(uGUI_InventoryTab), "OnPointerClick")]
internal static class uGUI_InventoryTab_OnPointerClick_Patch
{
	private static bool IsConfiguredKeyHeld(KeyCode key)
	{
		if ((int)key == 0)
		{
			return false;
		}
		if (Input.GetKey(key))
		{
			return true;
		}
		if ((int)key == 308 && Input.GetKey((KeyCode)307))
		{
			return true;
		}
		if ((int)key == 307 && Input.GetKey((KeyCode)308))
		{
			return true;
		}
		if ((int)key == 306 && Input.GetKey((KeyCode)305))
		{
			return true;
		}
		if ((int)key == 305 && Input.GetKey((KeyCode)306))
		{
			return true;
		}
		if ((int)key == 304 && Input.GetKey((KeyCode)303))
		{
			return true;
		}
		if ((int)key == 303 && Input.GetKey((KeyCode)304))
		{
			return true;
		}
		return false;
	}

	private static bool IsUsingGamepad()
	{
		try
		{
			return GameInput.IsPrimaryDeviceGamepad();
		}
		catch
		{
			return false;
		}
	}

	[HarmonyPrefix]
	[HarmonyPriority(0)]
	private static bool Prefix(InventoryItem item, int button)
	{
		if (ItemDragManager.isDragging || item == null || (Object)(object)Inventory.main == (Object)null)
		{
			return true;
		}
		if (IsUsingGamepad())
		{
			return true;
		}
		if (HotkeyFocusGuard.ShouldIgnoreHotkey())
		{
			return true;
		}
		bool splitPromptHeld = IsConfiguredKeyHeld(StackConfig.SplitPromptKey);
		bool moveHalfHeld = IsConfiguredKeyHeld(StackConfig.MoveHalfKey);
		bool mergeAllHeld = IsConfiguredKeyHeld(StackConfig.MergeAllKey);
		// A failed stack gesture must not become an eat/use action (including
		// single items and consumables that are currently excluded from stacking).
		bool allowVanillaClick = true;
		if (splitPromptHeld || moveHalfHeld || mergeAllHeld)
		{
			ItemAction action = Inventory.main.GetItemAction(item, button);
			allowVanillaClick = action != ItemAction.Eat && action != ItemAction.Use;
		}
		if (button == 0 && mergeAllHeld && !splitPromptHeld && !moveHalfHeld)
		{
			if (StackConsolidation.TryMergeAllLike(item))
			{
				return false;
			}
			if ((Object)(object)item.item != (Object)null && StackRules.IsConsumableStackingCandidate(item.item))
			{
				return false;
			}
			return allowVanillaClick;
		}
		IItemsContainer oppositeContainer = Inventory.main.GetOppositeContainer(item);
		if (button == 0 && (Object)(object)item.item != (Object)null && Stack.CountOf(item.item) > 1 && PartialTransferOne.IsSingleUnitInsertTarget(oppositeContainer) && !ReactorFeedHelper.IsReactorContainer(oppositeContainer))
		{
			if (PartialTransferOne.TryStart(item))
			{
				return false;
			}
			return allowVanillaClick;
		}
		if ((button == 0 || button == 1) && (Object)(object)item.item != (Object)null && Stack.CountOf(item.item) > 1 && ReactorFeedHelper.IsReactorContainer(oppositeContainer))
		{
			if (PartialTransferOne.TryStart(item))
			{
				return false;
			}
			return allowVanillaClick;
		}
		bool flag = splitPromptHeld;
		if (button == 0 && flag)
		{
			if ((Object)(object)item.item != (Object)null && (object)item.container == Inventory.main.container && Stack.CountOf(item.item) > 1)
			{
				StackSplitPrompt.TryOpen(item);
				return false;
			}
			return allowVanillaClick;
		}
		bool flag2 = moveHalfHeld;
		if (button == 0 && flag2 && ((int)Inventory.main.GetAllItemActions(item) & 0x20) != 0)
		{
			if (Stack.CountOf(item.item) > 1)
			{
				PartialTransferOne.TryStartHalf(item);
			}
			return false;
		}
		if (button != 1)
		{
			return allowVanillaClick;
		}
		if (((int)Inventory.main.GetAllItemActions(item) & 0x20) == 0)
		{
			return allowVanillaClick;
		}
		if (Stack.CountOf(item.item) <= 1)
		{
			if (StackRules.CanStack(item.item))
			{
				Inventory.main.ExecuteItemAction((ItemAction)32, item);
				return false;
			}
			return allowVanillaClick;
		}
		PartialTransferOne.TryStart(item);
		return false;
	}
}
