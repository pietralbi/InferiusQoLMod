namespace InferiusQoL.Features.MobileResourceScanner;

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

// One state per HUD tracker, never per save/process. No Update component and no
// recurring allocations: source checks are shared by all hooks within a frame.
internal sealed class MobileScannerTrackerState
{
    private static readonly ConditionalWeakTable<uGUI_ResourceTracker, MobileScannerTrackerState> States = new();
    private static uGUI_ResourceTracker? currentTracker;
    private static MobileScannerTrackerState? current;

    internal static MobileScannerTrackerState Get(uGUI_ResourceTracker tracker)
    {
        if (ReferenceEquals(currentTracker, tracker) && current != null)
            return current;
        currentTracker = tracker;
        return current = States.GetValue(tracker, _ => new MobileScannerTrackerState());
    }

    internal static MobileScannerTrackerState? Current => current;
    internal static bool IsCurrent(uGUI_ResourceTracker tracker) => ReferenceEquals(currentTracker, tracker);

    internal static void Remove(uGUI_ResourceTracker tracker)
    {
        States.Remove(tracker);
        if (!ReferenceEquals(currentTracker, tracker)) return;
        currentTracker = null;
        current = null;
    }

    internal int CheckedFrame = -1;
    // Eligibility result: 0 = vanilla/linger, 1 = handheld, 2 = vehicle module.
    internal int Source;
    internal TechType TechType;
    internal int SelectionVersion;
    internal float VisibleUntil;
    internal float NextPowerWarningTime;
#if BELOWZERO
    internal bool ForcedVisible;
#endif
    internal bool OwnsSchedule;
    internal bool RefreshPending;
    internal int IntervalSeconds = -1;
    internal int LastScanSource;
    internal TechType LastScanTechType;
    internal int LastScanVersion = -1;
    internal int VehicleTargetCount = -1;
    internal readonly List<ResourceTrackerDatabase.ResourceInfo> ScanBuffer = new();
    private readonly Dictionary<string, long> discoveryOrder = new(StringComparer.Ordinal);
    private readonly List<OrderedNode> orderedNodes = new();
    private long nextOrder;

    private readonly struct OrderedNode
    {
        internal readonly ResourceTrackerDatabase.ResourceInfo Node;
        internal readonly long Order;
        internal OrderedNode(ResourceTrackerDatabase.ResourceInfo node, long order) { Node = node; Order = order; }
    }

    private static readonly Comparison<OrderedNode> CompareOrder = (left, right) => left.Order.CompareTo(right.Order);

    internal bool IsLingering(bool enabled, float now) => enabled && now < VisibleUntil;

    internal void Observe(int source, TechType techType, int version, bool enabled, float now, int lingerSeconds)
    {
        if (source != 0)
        {
            VisibleUntil = now + Mathf.Max(0, lingerSeconds);
            if (source != Source || techType != TechType || version != SelectionVersion)
                RefreshPending = true;
        }
        Source = source;
        TechType = techType;
        SelectionVersion = version;
        if (source == 0 && !IsLingering(enabled, now))
            RefreshPending = false;
    }

    // Restore vanilla's ten-second refresh only when this tracker previously
    // changed it. Never cancel/re-register invokes during steady-state rendering.
    internal void SetMobileSchedule(uGUI_ResourceTracker tracker, int seconds)
    {
        if (OwnsSchedule && IntervalSeconds == seconds) return;
        tracker.CancelInvoke("GatherNodes");
        tracker.InvokeRepeating("GatherNodes", seconds, seconds);
        IntervalSeconds = seconds;
        OwnsSchedule = true;
    }

    internal bool RestoreVanillaSchedule(uGUI_ResourceTracker tracker)
    {
        if (!OwnsSchedule) return false;
        tracker.CancelInvoke("GatherNodes");
        tracker.InvokeRepeating("GatherNodes", 10f, 10f);
        IntervalSeconds = -1;
        OwnsSchedule = false;
        LastScanSource = 0;
        LastScanTechType = TechType.None;
        LastScanVersion = -1;
        VehicleTargetCount = -1;
        return true;
    }

    internal static string GetOrderKey(ResourceTrackerDatabase.ResourceInfo info)
    {
        if (!string.IsNullOrEmpty(info.uniqueId)) return info.uniqueId;
        var position = info.position;
        return $"{info.techType}:{position.x:0.###}:{position.y:0.###}:{position.z:0.###}";
    }

    private long EnsureOrder(ResourceTrackerDatabase.ResourceInfo node)
    {
        var key = GetOrderKey(node);
        if (!discoveryOrder.TryGetValue(key, out var order))
            discoveryOrder.Add(key, order = nextOrder++);
        return order;
    }

    internal void ApplyTargetLimit(List<ResourceTrackerDatabase.ResourceInfo> scanned, HashSet<ResourceTrackerDatabase.ResourceInfo> targets, int maxTargets)
    {
        foreach (var node in targets) EnsureOrder(node);
        foreach (var node in scanned) { EnsureOrder(node); targets.Add(node); }
        if (targets.Count <= maxTargets) return;

        // Resolve keys once per target, rather than twice for every comparison.
        orderedNodes.Clear();
        foreach (var node in targets) orderedNodes.Add(new OrderedNode(node, EnsureOrder(node)));
        orderedNodes.Sort(CompareOrder);
        targets.Clear();
        for (int i = Math.Max(0, orderedNodes.Count - maxTargets); i < orderedNodes.Count; i++)
            targets.Add(orderedNodes[i].Node);
        orderedNodes.Clear();
    }

    internal void RemoveResource(ResourceTrackerDatabase.ResourceInfo info, HashSet<ResourceTrackerDatabase.ResourceInfo> nodes)
    {
        discoveryOrder.Remove(GetOrderKey(info));
        // Reference removal is the common case. Only compare non-empty IDs:
        // unrelated nodes without IDs must not disappear together.
        nodes.Remove(info);
        if (string.IsNullOrEmpty(info.uniqueId)) return;
        ScanBuffer.Clear();
        foreach (var node in nodes)
            if (node.uniqueId == info.uniqueId) ScanBuffer.Add(node);
        foreach (var node in ScanBuffer) nodes.Remove(node);
        ScanBuffer.Clear();
    }
}
