#if BELOWZERO
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace InferiusQoL.Features.InventoryStacking.Patches;

[HarmonyPatch(typeof(SnowBall), nameof(SnowBall.Throw))]
internal static class SnowBall_Throw_StackedSplit_Patch
{
    private static readonly HashSet<SnowBall> s_pendingThrows = new();

    [HarmonyPrefix]
    private static bool Prefix(SnowBall __instance)
    {
        if (s_pendingThrows.Contains(__instance))
        {
            __instance._isInUse = false;
            __instance.throwing = false;
            return false;
        }

        if (Player.main == null || Stack.CountOf(__instance.pickupable) <= 1)
            return true;

        __instance._isInUse = false;
        __instance.throwing = false;
        s_pendingThrows.Add(__instance);
        Player.main.StartCoroutine(ThrowOne(__instance, __instance.transform.position,
            MainCamera.camera.transform.forward * 10f));
        return false;
    }

    private static IEnumerator ThrowOne(SnowBall source, Vector3 position, Vector3 velocity)
    {
        var pickupable = source.pickupable;
        var inventoryItem = pickupable.inventoryItem;
        var spawned = new StackedPrefab<SnowBall>();
        try
        {
            yield return StackedPrefabFactory.Instantiate(TechType.SnowBall, 1, spawned, pickupable);
            if (spawned.Pickupable == null)
                yield break;

            if (pickupable == null || pickupable.inventoryItem != inventoryItem || Stack.CountOf(pickupable) <= 1)
            {
                Object.Destroy(spawned.GameObject);
                yield break;
            }

            // Drop invokes the native snowball handler for impact and pickup state.
            spawned.Pickupable.Drop(position, velocity);
            Stack.Add(pickupable, -1);
            StackIconRefresher.Trigger();
        }
        finally
        {
            s_pendingThrows.Remove(source);
        }
    }
}
#endif
