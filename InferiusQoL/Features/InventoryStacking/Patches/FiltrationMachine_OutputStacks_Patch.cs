namespace InferiusQoL.Features.InventoryStacking.Patches;

using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

[HarmonyPatch]
internal static class FiltrationMachine_OutputStackCount_Patch
{
    [HarmonyTargetMethods]
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(FiltrationMachine), "TryFilterWater");
        yield return AccessTools.Method(typeof(FiltrationMachine), "TryFilterSalt");
    }

    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var getCount = AccessTools.Method(typeof(ItemsContainer), nameof(ItemsContainer.GetCount), new[] { typeof(TechType) });
        var countSlots = AccessTools.Method(typeof(FiltrationMachine_OutputStackCount_Patch), nameof(CountFilledOutputSlots));
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(getCount))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = countSlots;
            }
            yield return instruction;
        }
    }

    internal static int CountFilledOutputSlots(ItemsContainer container, TechType tech)
    {
        if (tech != TechType.Salt && (tech != TechType.BigFilteredWater || !StackConfig.ConsumablesStackable))
            return container.GetCount(tech);

        // Vanilla compares this value to maxSalt/maxWater (normally two).
        // A partially filled second stack must leave production enabled.
        return Stack.TotalStackUnits(container, tech) / StackConfig.MaxStackSize;
    }
}

[HarmonyPatch(typeof(FiltrationMachine), "Spawn")]
internal static class FiltrationMachine_Spawn_OutputStack_Patch
{
    [HarmonyPrefix]
    private static bool Prefix(FiltrationMachine __instance,
#if BELOWZERO
        Pickupable prefab,
#else
        GameObject prefab,
#endif
        ref bool __result)
    {
        var pickupable = prefab != null ? prefab.GetComponent<Pickupable>() : null;
        if (pickupable == null || __instance.storageContainer == null)
            return true;

        if (!TryMergeOutput(__instance.storageContainer.container, pickupable))
            return true;

        __result = true;
        return false;
    }

    internal static bool TryMergeOutput(ItemsContainer container, Pickupable prefab)
    {
        if (container == null || prefab == null || !StackRules.CanStack(prefab))
            return false;

        var tech = prefab.GetTechType();
        if (tech != TechType.Salt && tech != TechType.BigFilteredWater)
            return false;

        var items = container.GetItems(tech);
        if (items == null)
            return false;

        foreach (var item in items)
        {
            var target = item?.item;
            if (target == null || !StackRules.CanStack(target)
                || Stack.CountOf(target) >= StackConfig.MaxStackSize || !StackQuality.CanMerge(target, prefab))
                continue;

            // Native Spawn checks only empty grid space. Merge directly so a
            // full four-row output grid can still fill its partial stacks.
            StackQuality.AverageInto(target, Stack.CountOf(target), prefab, 1);
            Stack.Add(target, 1);
            StackIconRefresher.Trigger();
            return true;
        }

        return false;
    }
}

[HarmonyPatch(typeof(FiltrationMachine), "UpdateFiltering")]
internal static class FiltrationMachine_Resume_OutputStacks_Patch
{
    [HarmonyPrefix]
    private static void Prefix(FiltrationMachine __instance)
    {
        if (__instance.constructed < 1f || __instance.storageContainer == null
            || __instance.storageContainer.container == null)
            return;

        // Taking part of a stack does not remove a container row, so vanilla's
        // RemoveItem callback never fires. Also covers runtime stack-size changes.
        __instance.TryFilterWater();
        __instance.TryFilterSalt();
    }
}
