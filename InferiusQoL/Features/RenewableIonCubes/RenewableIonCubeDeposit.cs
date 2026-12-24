#if BELOWZERO
namespace InferiusQoL.Features.RenewableIonCubes;

using System;
using System.Collections;
using HarmonyLib;
using InferiusQoL.Config;
using ProtoBuf;
using UWE;
using UnityEngine;

[ProtoContract]
public sealed class RenewableIonCubeDeposit : MonoBehaviour
{
    private const float RegrowthSeconds = 120f;

    [ProtoMember(1)]
    private float regrowAt;

    internal static bool EnabledForWorld { get; set; }

    private void Start()
    {
        var deposit = GetComponent<Drillable>();
        if (EnabledForWorld)
        {
            deposit.deleteWhenDrilled = false;
            deposit.onDrilled += OnDrilled;
        }

        if (regrowAt > 0f || (deposit.health != null && Array.TrueForAll(deposit.health, health => health <= 0f)))
            StartCoroutine(HandleDepletion(deposit));
    }

    private void OnDrilled(Drillable deposit)
    {
        regrowAt = DayNightCycle.main.timePassedAsFloat + RegrowthSeconds;
        StartCoroutine(HandleDepletion(deposit));
    }

    private IEnumerator HandleDepletion(Drillable deposit)
    {
        // Let the vanilla drillable and tracker finish Start when restoring a saved deposit.
        yield return null;

        var tracker = GetComponent<ResourceTracker>();
        if (tracker != null)
            tracker.OnBreakResource();

        if (!EnabledForWorld)
            yield break;

        var poll = new WaitForSeconds(1f);
        while (DayNightCycle.main == null || DayNightCycle.main.timePassedAsFloat < regrowAt)
            yield return poll;

        deposit.Restore();
        regrowAt = 0f;
        if (tracker != null)
            tracker.UpdatePosition();
    }
}

[HarmonyPatch(typeof(LargeWorldStreamer), nameof(LargeWorldStreamer.Initialize))]
internal static class LargeWorldStreamer_Initialize_RenewableIonCubePatch
{
    private static void Prefix(LargeWorldStreamer __instance)
    {
        if (!__instance.inited)
            RenewableIonCubeDeposit.EnabledForWorld = InferiusConfig.Instance.RenewableIonCubesEnabled;
    }
}

[HarmonyPatch(typeof(EntityCell), nameof(EntityCell.AwakeAsync))]
internal static class EntityCell_AwakeAsync_RenewableIonCubePatch
{
    // The western Arctic Spires deposit in Below Zero's baked world.
    private static readonly Int3 DepositBatch = new Int3(3, 19, 13);
    private static readonly Int3 DepositCell = new Int3(4, 1, 3);
    private const int DepositCellLevel = 1;
    private const string DepositId = "6991c768-c393-4d5d-a459-a1fcfcc24b3a";
    private const string DepositClassId = "41406e76-4b4c-4072-86f8-f5b8e6523b73";
    private static readonly Vector3 LocalPosition = new Vector3(12.040039f, 3.459999f, 10.100006f);
    private static readonly Quaternion LocalRotation = new Quaternion(0.07109634f, 0.09856826f, -0.45388448f, 0.88273358f);

    private static void Postfix(EntityCell __instance, ref IEnumerator __result)
    {
        if (RenewableIonCubeDeposit.EnabledForWorld
            && __instance.Level == DepositCellLevel && __instance.BatchId == DepositBatch && __instance.CellId == DepositCell)
            __result = EnsureRenewableDeposit(__instance, __result);
    }

    private static IEnumerator EnsureRenewableDeposit(EntityCell cell, IEnumerator awake)
    {
        // The saved cell takes precedence over the baked cell and may already contain the deposit.
        yield return awake;

        if (cell.CurrentState != EntityCell.State.IsAwake)
            yield break;

        if (!UniqueIdentifier.TryGetIdentifier(DepositId, out var identifier) || identifier == null)
        {
            var request = PrefabDatabase.GetPrefabAsync(DepositClassId);
            try
            {
                yield return request;
                if (cell.CurrentState != EntityCell.State.IsAwake || !request.TryGetPrefab(out var prefab) || prefab == null)
                    yield break;

                cell.EnsureRoot();
                var restored = UnityEngine.Object.Instantiate(prefab, cell.liveRoot.transform, false);
                restored.transform.localPosition = LocalPosition;
                restored.transform.localRotation = LocalRotation;
                identifier = restored.GetComponent<PrefabIdentifier>();
                identifier.Id = DepositId;
                restored.SetActive(true);
            }
            finally
            {
                request.Release();
            }
        }

        if (identifier.ClassId == DepositClassId && identifier.GetComponent<RenewableIonCubeDeposit>() == null)
            identifier.gameObject.AddComponent<RenewableIonCubeDeposit>();
    }
}
#endif
