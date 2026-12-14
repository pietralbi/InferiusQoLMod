#if BELOWZERO
namespace InferiusQoL.Features.InventoryStacking.Patches;

using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

// Both feeding cinematics destroy the held GameObject directly, bypassing
// Inventory.DestroyItem and its existing single-unit stack handling.
[HarmonyPatch]
internal static class SnowStalker_FruitStackConsume_Patch
{
    [HarmonyTargetMethods]
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(SnowStalkerGoToPlayerWithFruit), "OnEat");
        yield return AccessTools.Method(typeof(SnowStalkerBabyInteractions), "StopInteraction");
    }

    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var destroy = AccessTools.Method(typeof(Object), nameof(Object.Destroy), new[] { typeof(Object) });
        var consume = AccessTools.Method(typeof(SnowStalker_FruitStackConsume_Patch), nameof(ConsumeFruit));
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(destroy))
                instruction.operand = consume;
            yield return instruction;
        }
    }

    internal static void ConsumeFruit(Object target)
    {
        var fruit = target as GameObject;
        var pickupable = fruit != null ? fruit.GetComponent<Pickupable>() : null;
        // Honor an existing stack even if consumable stacking was since disabled.
        if (fruit != null && pickupable != null && pickupable.GetTechType() == TechType.SnowStalkerFruit
            && Stack.CountOf(pickupable) > 1)
        {
            Stack.Add(pickupable, -1);
            // The baby hides its food at OnEat and destroys it at cinematic end.
            fruit.SetActive(true);
            StackIconRefresher.Trigger();
            return;
        }

        Object.Destroy(target);
    }
}
#endif
