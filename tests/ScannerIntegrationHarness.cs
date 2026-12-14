namespace InferiusQoL.Features.MobileResourceScanner {
    using System;
    using System.Collections.Generic;
    using InferiusQoL.Config;
    using System.Linq;
    using System.Reflection;
    using System.Reflection.Emit;
    using HarmonyLib;
    using UnityEngine;
    internal static partial class MobileResourceScannerFeature {
        private enum ScannerSource { Handheld, VehicleModule }
        internal sealed class ScannerVehicleContext {
            public EnergyMixin Energy = new EnergyMixin();
            public bool HasEnoughEnergy(float amount) => Energy.charge >= amount;
            public bool ConsumeEnergy(float amount) => Energy.ConsumeEnergy(amount);
        }
        private const float MinimumVehicleEnergy = .01f, ScannerBasePowerConsumptionPerSecond = .15f;
        internal static TechType _scannerTechType = TechType.Titanium, _moduleTechType = TechType.Copper;
        private static string _scannerTechName, _moduleTechName;
        private static int _scannerSelectionVersion, _moduleSelectionVersion;
        private static ScannerVehicleContext _cachedVehicleContext;
        private static InferiusConfig Config => InferiusConfig.Instance;
        internal static bool Enabled => Config.MobileResourceScannerEnabled;
        internal static ScannerTool Tool = new ScannerTool();
        internal static ScannerVehicleContext Vehicle;
        internal static bool Holding = true, Equipped = true;
        internal static int EligibilityChecks, Pulses;
        private static bool TryGetPilotedVehicleWithModule(out ScannerVehicleContext vehicle) { EligibilityChecks++; vehicle = Vehicle; return vehicle != null; }
        private static bool CanUseHeldScannerSource() => Equipped && Holding && Tool.energyMixin.charge > 0;
        private static bool TryGetHeldScanner(out ScannerTool scanner) { scanner = Tool; return Holding; }
        private static void PlayVehicleModuleScanPulse() { Pulses++; }
        private static void ResetVehicleScannerHudCount() { if (MobileScannerTrackerState.Current != null) MobileScannerTrackerState.Current.VehicleTargetCount = -1; }
        private static void CloseMenu() {}
        internal static void Select(bool vehicle, TechType type) => SetCurrentResource(vehicle ? ScannerSource.VehicleModule : ScannerSource.Handheld, type);
    }
}

public static class ScannerIntegrationTests {
    static void Check(bool pass, string message) { if (!pass) throw new System.Exception(message); }
    static void Near(float actual, float expected, string message) => Check(System.Math.Abs(actual - expected) < .0001f, message + ": " + actual);
    static readonly System.Reflection.MethodInfo Style = typeof(InferiusQoL.Features.ScannerRoom.DynamicScannerBlipsFeature)
        .GetNestedType("UpdateBlipsPatch", System.Reflection.BindingFlags.NonPublic)
        .GetMethod("Postfix", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
    static void Draw(uGUI_ResourceTracker tracker) {
        InferiusQoL.Features.MobileResourceScanner.MobileScannerTrackerUpdatePatch.Prefix(tracker);
#if SUBNAUTICA
        tracker.visible = InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.GetScannerCountFallback(Inventory.main.equipment.Count, tracker) > 0;
#endif
        // Vanilla assigns one blip per node in front of the camera.
        int count = 0;
        foreach (var node in tracker.nodes) if (UnityEngine.Vector3.Dot(node.position - MainCamera.camera.transform.position, MainCamera.camera.transform.forward) > 0) count++;
        while (tracker.blips.Count < count) tracker.blips.Add(new uGUI_ResourceTracker.Blip());
        Style.Invoke(null, new object[] { tracker });
    }
    static void Late(uGUI_ResourceTracker tracker) {
        if (!tracker.gatherNextTick) return;
        GatherScanned(tracker); tracker.gatherNextTick = false;
    }
    static void GatherScanned(uGUI_ResourceTracker tracker) {
        if (InferiusQoL.Features.MobileResourceScanner.MobileScannerTrackerGatherScannedPatch.Prefix(tracker)) {
            tracker.nodes.Clear(); if (VanillaNode != null) tracker.nodes.Add(VanillaNode); VanillaScans++;
        }
    }
    static void Tick(uGUI_ResourceTracker tracker) {
        if (InferiusQoL.Features.MobileResourceScanner.MobileScannerTrackerGatherNodesPatch.Prefix(tracker)) GatherScanned(tracker);
    }
    static ResourceTrackerDatabase.ResourceInfo Node(string id, float distance, TechType type = TechType.Titanium) => new ResourceTrackerDatabase.ResourceInfo { uniqueId = id, position = new UnityEngine.Vector3(0, 0, distance), techType = type };
    static void Advance(float seconds) { UnityEngine.Time.time += seconds; UnityEngine.Time.frameCount++; }
    static ResourceTrackerDatabase.ResourceInfo VanillaNode;
    static int VanillaScans;

    public static string Run() {
        var cfg = InferiusQoL.Config.InferiusConfig.Instance;
        var tracker = new uGUI_ResourceTracker();
        var near = Node("near", 50); var far = Node("far", 200); var copper = Node("copper", 50, TechType.Copper);
        ResourceTrackerDatabase.Available.AddRange(new[] { near, far, copper });
        Draw(tracker); Late(tracker); Draw(tracker);
        Check(ResourceTrackerDatabase.Scans == 1, "one immediate initial mobile refresh");
        Near(InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.Tool.energyMixin.Drawn, 1.5f, "unchanged handheld cost");
        Near(tracker.blips[0].rect.localScale.x, .6f, "handheld near blip scale");
        Near(tracker.blips[1].rect.localScale.x, .2f, "handheld far scale");
        Near(tracker.blips[1].text.alpha, 0, "handheld far label hidden");
        Check(tracker.blips[0].text.value == "Titanium\r\n50m", "handheld distance text");

        for (int i = 0; i < 200; i++) { Advance(.01f); Draw(tracker); Late(tracker); }
        Check(ResourceTrackerDatabase.Scans == 1, "no per-frame rescanning");
        Check(tracker.Schedules == 1, "no steady-state rescheduling");
        int checks = InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.EligibilityChecks;
        for (int i = 0; i < 100; i++) InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.GetTrackerState(tracker);
        Check(InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.EligibilityChecks == checks, "source checks cached within frame");
        // Periodic scan plus a camera callback in the same frame must charge once.
        Advance(8); Tick(tracker); tracker.gatherNextTick = true; Late(tracker);
        Check(ResourceTrackerDatabase.Scans == 2, "one scan for periodic tick plus camera callback");
        Near(InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.Tool.energyMixin.Drawn, 3, "two handheld charges");

        // Unequip: preserve both accumulated nodes and the original linger deadline.
        InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.Holding = false;
        Advance(.1f); Draw(tracker); Late(tracker); Tick(tracker);
        Check(tracker.nodes.Count == 2 && VanillaScans == 0, "linger retains mobile targets");
        var state = InferiusQoL.Features.MobileResourceScanner.MobileScannerTrackerState.Get(tracker);
        float deadline = state.VisibleUntil;
        Advance(20); Draw(tracker); Late(tracker);
        Near(state.VisibleUntil, deadline, "linger not extended while unequipped");
        Near(InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.Tool.energyMixin.Drawn, 3, "linger free of charge");

        // Vehicle handover refreshes exactly once and renders through Dynamic Blips.
        var vehicle = new InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.ScannerVehicleContext();
        InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.Vehicle = vehicle;
        cfg.MobileResourceScannerModuleIntervalSeconds = 5;
        Advance(.1f); Draw(tracker); Late(tracker); Draw(tracker);
        Check(tracker.nodes.Count == 1 && tracker.nodes.Contains(copper), "vehicle replaces handheld targets");
        Near(vehicle.Energy.Drawn, .75f, "vehicle scan cost unchanged");
        Near(tracker.ScheduledInterval, 5, "vehicle interval installed");
        Check(tracker.blips[0].text.value == "Copper\r\n50m", "pooled blip changed resource label");
        Check(state.VehicleTargetCount == 1, "vehicle pip target count");
        tracker.gatherNextTick = true; Late(tracker);
        Near(vehicle.Energy.Drawn, .75f, "resource/camera callbacks do not charge again");

        // Collection removes only matching nodes, including resources without IDs.
        var noId1 = Node(null, 20); var noId2 = Node(null, 30);
        tracker.nodes.Add(noId1); tracker.nodes.Add(noId2);
        InferiusQoL.Features.MobileResourceScanner.MobileScannerTrackerResourceRemovedPatch.Postfix(tracker, noId1);
        Check(!tracker.nodes.Contains(noId1) && tracker.nodes.Contains(noId2), "unrelated empty IDs retained");
        InferiusQoL.Features.MobileResourceScanner.MobileScannerTrackerResourceRemovedPatch.Postfix(tracker, copper);
        Check(!tracker.nodes.Contains(copper), "collected resource removed");

        // Depletion ends active scans, preserves linger, then restores Scanner Room.
        vehicle.Energy.charge = 0; VanillaNode = Node("room", 80);
        Advance(.1f); Draw(tracker); Late(tracker); Tick(tracker);
        Check(VanillaScans == 0, "depletion retains linger");
        Advance(91); Inventory.main.equipment.Count = 1; Draw(tracker); Late(tracker); Draw(tracker);
        Check(VanillaScans == 1 && tracker.nodes.Count == 1 && tracker.nodes.Contains(VanillaNode), "Scanner Room refreshed after linger");
        Near(tracker.ScheduledInterval, 10, "vanilla interval restored");
        Near(tracker.blips[0].rect.localScale.x, .36f, "Scanner Room dynamic styling");
        int schedules = tracker.Schedules; Advance(.1f); Draw(tracker); Late(tracker);
        Check(tracker.Schedules == schedules && VanillaScans == 1, "vanilla handover runs once");

        // Returning to handheld uses its own interval and clears Scanner Room nodes.
        InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.Vehicle = null;
        InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.Holding = true;
        cfg.MobileResourceScannerIntervalSeconds = 3;
        Advance(.1f); Draw(tracker); Late(tracker);
        Near(tracker.ScheduledInterval, 3, "handheld interval restored on return");
        Check(!tracker.nodes.Contains(VanillaNode), "old owner targets cleared");
        // Same resource selection still invalidates previous scan just as before.
        InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.Select(false, TechType.Copper);
        Advance(.1f); Draw(tracker); Late(tracker); Draw(tracker);
        Check(tracker.nodes.Count == 1 && tracker.nodes.Contains(copper), "resource selection refreshed");

        // Tracker replacement/save changes start cold, with no inherited linger,
        // refresh interval, warning throttle, scan order or forced HUD visibility.
        InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.OnTrackerDestroyed(tracker);
        Check(InferiusQoL.Features.MobileResourceScanner.MobileScannerTrackerState.Current == null, "destroy releases cached tracker");
        var freshTracker = new uGUI_ResourceTracker();
        var fresh = InferiusQoL.Features.MobileResourceScanner.MobileScannerTrackerState.Get(freshTracker);
        Check(fresh.VisibleUntil == 0 && fresh.IntervalSeconds == -1 && fresh.LastScanSource == 0 && fresh.NextPowerWarningTime == 0, "fresh tracker state");
        Advance(.1f); Draw(freshTracker); Late(freshTracker);
        Check(freshTracker.Schedules == 1, "same configured interval installed on a fresh tracker");
        // Two live tracker instances cannot share timers, buffers or ordering.
        var otherTracker = new uGUI_ResourceTracker();
        var other = InferiusQoL.Features.MobileResourceScanner.MobileScannerTrackerState.Get(otherTracker);
        Check(!object.ReferenceEquals(fresh, other) && !object.ReferenceEquals(fresh.ScanBuffer, other.ScanBuffer), "independent simultaneous trackers");
        other.VisibleUntil = 12345;
        Check(fresh.VisibleUntil != other.VisibleUntil, "independent linger deadlines");
        InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.OnTrackerDestroyed(otherTracker);
        Check(object.ReferenceEquals(fresh, InferiusQoL.Features.MobileResourceScanner.MobileScannerTrackerState.Get(freshTracker)), "destroying one tracker retains another tracker state");

        // Disabling the feature hands control back without linger or more energy.
        cfg.MobileResourceScannerEnabled = false;
        int scans = ResourceTrackerDatabase.Scans;
        Advance(.1f); Draw(freshTracker); Late(freshTracker);
        Check(!fresh.OwnsSchedule && ResourceTrackerDatabase.Scans == scans, "disable restores vanilla without mobile scan");

        // Re-enable and switch rapidly; each selection yields one charged scan,
        // never a scan for every blip update or resource-removal callback.
        cfg.MobileResourceScannerEnabled = true;
        cfg.MobileResourceScannerHighlightLingerSeconds = 0;
        Advance(.1f); Draw(freshTracker); Late(freshTracker);
        int activeScans = ResourceTrackerDatabase.Scans;
        InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.Holding = false;
        Advance(.1f); Draw(freshTracker); Late(freshTracker);
        Check(!fresh.OwnsSchedule && ResourceTrackerDatabase.Scans == activeScans, "zero linger returns to vanilla immediately");
        InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.Holding = true;
        Advance(.1f); Draw(freshTracker); Late(freshTracker);
        activeScans = ResourceTrackerDatabase.Scans;
        cfg.MobileResourceScannerIntervalSeconds = 7;
        Advance(.1f); Tick(freshTracker); freshTracker.gatherNextTick = true; Late(freshTracker);
        Near(freshTracker.ScheduledInterval, 7, "runtime interval change at next scheduled scan");
        Check(ResourceTrackerDatabase.Scans == activeScans + 1, "interval change has one scan");

#if SUBNAUTICA
        // Exercise the actual visibility transpiler's stack change: GetCount's
        // result is followed by ldarg.0 before calling the tracker-aware helper.
        var feature = typeof(InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature);
        var transpiler = feature.GetNestedType("ResourceTrackerIsVisibleNowPatch", System.Reflection.BindingFlags.NonPublic).GetMethod("Transpiler");
        var instructions = new[] { new HarmonyLib.CodeInstruction(System.Reflection.Emit.OpCodes.Callvirt, typeof(Equipment).GetMethod("GetCount")) };
        var rewritten = (System.Collections.Generic.IEnumerable<HarmonyLib.CodeInstruction>)transpiler.Invoke(null, new object[] { instructions });
        var codes = new System.Collections.Generic.List<HarmonyLib.CodeInstruction>(rewritten);
        Check(codes.Count == 3 && codes[1].opcode == System.Reflection.Emit.OpCodes.Ldarg_0 && ((System.Reflection.MethodInfo)codes[2].operand).GetParameters().Length == 2, "tracker argument in visibility transpiler");
#endif

        TestOrderAndAllocation();
        return "PASS: combined mobile/vehicle/Scanner Room + Dynamic Blips, energy counts, transitions, linger, depletion, collection, lifecycle, ordering and allocation checks";
    }

    static void TestOrderAndAllocation() {
        var state = new InferiusQoL.Features.MobileResourceScanner.MobileScannerTrackerState();
        var targets = new System.Collections.Generic.HashSet<ResourceTrackerDatabase.ResourceInfo>();
        var scanned = new System.Collections.Generic.List<ResourceTrackerDatabase.ResourceInfo>();
        for (int i = 0; i < 25; i++) scanned.Add(Node("order" + i, i));
        state.ApplyTargetLimit(scanned, targets, 10);
        for (int i = 0; i < 25; i++) Check(targets.Contains(scanned[i]) == (i >= 15), "original newest-discovery target eviction");
        var tracker = new uGUI_ResourceTracker();
        // Warm up JIT/collections before measuring allocation rather than timings.
        for (int i = 0; i < 100; i++) { state.ApplyTargetLimit(scanned, targets, 10); state.SetMobileSchedule(tracker, 3); state.Observe(1, TechType.Titanium, 0, true, 0, 90); }
        long before = System.GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10000; i++) { state.ApplyTargetLimit(scanned, targets, 10); state.SetMobileSchedule(tracker, 3); state.Observe(1, TechType.Titanium, 0, true, 0, 90); }
        long allocated = System.GC.GetAllocatedBytesForCurrentThread() - before;
        Check(allocated == 0, "warmed target limiting/state/scheduling must allocate zero bytes, got " + allocated);
        Check(tracker.Schedules == 1, "ten thousand steady schedule checks do not reschedule");
        // The real per-frame source resolver/cache must allocate nothing, too.
        var cachedTracker = new uGUI_ResourceTracker();
        for (int i = 0; i < 100; i++) { UnityEngine.Time.frameCount++; InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.GetTrackerState(cachedTracker); }
        int checks = InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.EligibilityChecks;
        before = System.GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10000; i++) {
            UnityEngine.Time.frameCount++;
            InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.GetTrackerState(cachedTracker);
            InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.GetTrackerState(cachedTracker);
        }
        allocated = System.GC.GetAllocatedBytesForCurrentThread() - before;
        Check(allocated == 0 && InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.EligibilityChecks == checks + 10000, "one allocation-free source resolution per frame");
    }

    // Comparative microbenchmark, deliberately separate from correctness tests:
    // real Unity frame times must be profiled in-game, not inferred from this.
    public static string Benchmark(bool withIds = false) {
        var nodes = new System.Collections.Generic.List<ResourceTrackerDatabase.ResourceInfo>();
        for (int i = 0; i < 500; i++) nodes.Add(Node(withIds ? "benchmark" + i : null, i + 1));
        var oldTargets = new System.Collections.Generic.HashSet<ResourceTrackerDatabase.ResourceInfo>();
        var newTargets = new System.Collections.Generic.HashSet<ResourceTrackerDatabase.ResourceInfo>();
        var oldOrder = new System.Collections.Generic.Dictionary<string, long>();
        var scratch = new System.Collections.Generic.List<ResourceTrackerDatabase.ResourceInfo>();
        var state = new InferiusQoL.Features.MobileResourceScanner.MobileScannerTrackerState();
        long order = 0;
        System.Action oldLimit = () => {
            foreach (var node in oldTargets) { string key = InferiusQoL.Features.MobileResourceScanner.MobileScannerTrackerState.GetOrderKey(node); if (!oldOrder.ContainsKey(key)) oldOrder[key] = order++; }
            foreach (var node in nodes) { string key = InferiusQoL.Features.MobileResourceScanner.MobileScannerTrackerState.GetOrderKey(node); if (!oldOrder.ContainsKey(key)) oldOrder[key] = order++; oldTargets.Add(node); }
            scratch.Clear(); scratch.AddRange(oldTargets);
            scratch.Sort((a, b) => oldOrder[InferiusQoL.Features.MobileResourceScanner.MobileScannerTrackerState.GetOrderKey(a)].CompareTo(oldOrder[InferiusQoL.Features.MobileResourceScanner.MobileScannerTrackerState.GetOrderKey(b)]));
            oldTargets.Clear(); for (int i = scratch.Count - 100; i < scratch.Count; i++) oldTargets.Add(scratch[i]);
        };
        for (int i = 0; i < 10; i++) { oldLimit(); state.ApplyTargetLimit(nodes, newTargets, 100); }
        Check(oldTargets.SetEquals(newTargets), "benchmark preserves original target selection");
        const int iterations = 100;
        var watch = new System.Diagnostics.Stopwatch();
        long before = System.GC.GetAllocatedBytesForCurrentThread(); watch.Start();
        for (int i = 0; i < iterations; i++) oldLimit();
        watch.Stop(); long oldBytes = System.GC.GetAllocatedBytesForCurrentThread() - before; double oldMs = watch.Elapsed.TotalMilliseconds;
        before = System.GC.GetAllocatedBytesForCurrentThread(); watch.Restart();
        for (int i = 0; i < iterations; i++) state.ApplyTargetLimit(nodes, newTargets, 100);
        watch.Stop(); long newBytes = System.GC.GetAllocatedBytesForCurrentThread() - before; double newMs = watch.Elapsed.TotalMilliseconds;
        Check(oldTargets.SetEquals(newTargets) && newBytes <= oldBytes, "optimized sorting does not increase allocation and preserves identical targets");
        return System.String.Format(System.Globalization.CultureInfo.InvariantCulture,
            "Target-limit microbenchmark (500 nodes {4}, 100 refreshes): original {0:F1} ms / {1:N0} bytes; optimized {2:F1} ms / {3:N0} bytes. Host runtime, not Unity FPS.", oldMs, oldBytes, newMs, newBytes, withIds ? "with IDs" : "without IDs");
    }
}
