namespace InferiusQoL.Features.AquariumBreeding;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BepInEx.Bootstrap;
using HarmonyLib;
using InferiusQoL.Config;
using InferiusQoL.Logging;
using UnityEngine;
using Object = UnityEngine.Object;

internal static class AquariumBreedingFeature
{
    private const string StandaloneGuid = "telmo.subnautica.aquariumbreedingbepinex";
    private static readonly ConditionalWeakTable<Aquarium, BreedingState> States = new();

    internal static bool External { get; private set; }
    internal static bool Active => InferiusConfig.Instance.AquariumBreedingEnabled && !External;
    internal static double IntervalSeconds => Math.Max(5, Math.Min(100, InferiusConfig.Instance.AquariumBreedingMinutes)) * 60d;

    internal static void Init()
    {
        External = Chainloader.PluginInfos.ContainsKey(StandaloneGuid);
        if (External)
            QoLLog.Warning(Category.Core, "Standalone Aquarium Breeding detected; its breeding takes precedence. Remove its DLL to use the Inferius toggle.");
    }

    private sealed class BreedingState
    {
        internal readonly double IntervalSeconds;
        internal readonly List<BreedTime> Schedule = new();
        internal bool Busy;
        internal bool Cancelled;

        internal BreedingState(double intervalSeconds) => IntervalSeconds = intervalSeconds;
    }

    private readonly struct BreedTime
    {
        internal readonly TechType FishType;
        internal readonly double Time;
        internal readonly int Count;

        internal BreedTime(TechType fishType, double time, int count)
        {
            FishType = fishType;
            Time = time;
            Count = count;
        }
    }

    // Scale the original species staggering with the selected interval.
    // Verified in both games: CreatureEgg defaults daysBeforeHatching to 1;
    // GetHatchDuration returns 1200 * daysBeforeHatching (without fastHatch).
    internal static double NextBreedTime(TechType fishType, double now)
    {
        double interval = IntervalSeconds;
        double cycle = interval * 2d;
        double time = now - now % cycle + (int)fishType % 12 * (interval / 12d);
        while (time < now)
            time += interval;
        return time;
    }

    private static void Clear(Aquarium aquarium)
    {
        if (States.TryGetValue(aquarium, out var state))
            state.Cancelled = true;
        States.Remove(aquarium);
    }

    private static void Refresh(Aquarium aquarium)
    {
        var container = aquarium.storageContainer?.container;
        if (!Active || DayNightCycle.main == null || container == null || container.count == 0)
        {
            Clear(aquarium);
            return;
        }

        double interval = IntervalSeconds;
        if (States.TryGetValue(aquarium, out var previous) && previous.IntervalSeconds != interval)
            Clear(aquarium);
        var state = States.GetValue(aquarium, _ => new BreedingState(interval));
        state.Schedule.Clear();
        double now = DayNightCycle.main.timePassed;
        foreach (var fishType in container.GetItemTypes())
        {
            int pairs = container.GetCount(fishType) / 2;
            if (pairs > 0)
            {
                double next = NextBreedTime(fishType, now);
                if (state.Busy && next <= now)
                    next += interval;
                state.Schedule.Add(new BreedTime(fishType, next, pairs));
            }
        }
    }

    private static bool CanBreed(Aquarium aquarium, BreedingState state, ItemsContainer container)
    {
        return Active && aquarium != null && aquarium.isActiveAndEnabled && !state.Cancelled
            && state.IntervalSeconds == IntervalSeconds
            && aquarium.subscribed && aquarium.storageContainer != null
            && aquarium.storageContainer.container == container
            // Vanilla AddItem needs a free visual track even if a mod enlarged the grid.
            && aquarium.trackObjects != null && container.count < aquarium.trackObjects.Length;
    }

    private static void Tick(Aquarium aquarium)
    {
        if (!Active)
        {
            Clear(aquarium);
            return;
        }
        var container = aquarium.storageContainer?.container;
        if (DayNightCycle.main == null || container == null || !aquarium.subscribed)
            return;
        // Initialize loaded aquariums without requiring a new fish transfer.
        if (!States.TryGetValue(aquarium, out var state))
        {
            Refresh(aquarium);
            return;
        }
        if (state.IntervalSeconds != IntervalSeconds)
        {
            Refresh(aquarium);
            return;
        }
        if (state.Busy || !CanBreed(aquarium, state, container) || !container.HasRoomFor(1, 1))
            return;

        double now = DayNightCycle.main.timePassed;
        List<BreedTime>? due = null;
        foreach (var entry in state.Schedule)
            if (entry.Time <= now)
            {
                due ??= new List<BreedTime>();
                due.Add(entry);
            }
        if (due == null)
            return;

        // Consume the interval before yielding, even at an exact time boundary.
        // A slow prefab request must never start another batch next frame.
        state.Busy = true;
        Refresh(aquarium);
        aquarium.StartCoroutine(Breed(aquarium, state, container, due));
    }

    private static IEnumerator Breed(Aquarium aquarium, BreedingState state,
        ItemsContainer container, List<BreedTime> due)
    {
        try
        {
            foreach (var entry in due)
            {
                // Newborns join the next breeding interval.
                int count = Math.Min(entry.Count, container.GetCount(entry.FishType) / 2);
                var size = TechData.GetItemSize(entry.FishType);
                for (int i = 0; i < count; i++)
                {
                    if (!CanBreed(aquarium, state, container) || !container.HasRoomFor(size.x, size.y))
                        yield break;

                    var task = CraftData.GetPrefabForTechTypeAsync(entry.FishType, true);
                    yield return task;
                    // Parents, capacity, settings and tank lifetime can change while loading.
                    if (!CanBreed(aquarium, state, container) || container.GetCount(entry.FishType) < 2
                        || !container.HasRoomFor(size.x, size.y))
                        break;
                    var prefab = task.GetResult();
                    if (prefab == null)
                        break;

                    var fish = Object.Instantiate(prefab);
                    var pickupable = fish.GetComponent<Pickupable>();
                    if (pickupable == null || fish.GetComponent<AquariumFish>() == null)
                    {
                        Object.Destroy(fish);
                        break;
                    }
                    pickupable.Pickup(false);
                    if (container.AddItem(pickupable) == null)
                    {
                        Object.Destroy(fish);
                        break;
                    }
                }
            }
        }
        finally
        {
            state.Busy = false;
        }
    }

    // BZ has no Aquarium.Update. LateUpdate exists in both games and first
    // establishes vanilla subscriptions and the fish display before breeding.
    // BZ's Seatruck Aquarium Module also has an Aquarium per side, each bound
    // to its collector's storage and eight visual tracks; this hook covers both.
    [HarmonyPatch(typeof(Aquarium), "LateUpdate")]
    private static class AquariumLateUpdatePatch
    {
        private static void Postfix(Aquarium __instance) => Tick(__instance);
    }

    [HarmonyPatch(typeof(Aquarium), "AddItem")]
    private static class AquariumAddItemPatch
    {
        private static void Postfix(Aquarium __instance) => Refresh(__instance);
    }

    [HarmonyPatch(typeof(Aquarium), "RemoveItem")]
    private static class AquariumRemoveItemPatch
    {
        private static void Postfix(Aquarium __instance) => Refresh(__instance);
    }

    [HarmonyPatch(typeof(Aquarium), "OnDisable")]
    private static class AquariumDisablePatch
    {
        private static void Postfix(Aquarium __instance) => Clear(__instance);
    }
}
