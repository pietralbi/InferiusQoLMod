namespace InferiusQoL.Features.MobileResourceScanner;

using HarmonyLib;
using UnityEngine;

[HarmonyPatch(typeof(uGUI_ResourceTracker), "OnDestroy")]
internal static class MobileScannerTrackerDestroyPatch
{
    private static void Postfix(uGUI_ResourceTracker __instance) => MobileResourceScannerFeature.OnTrackerDestroyed(__instance);
}

// Source changes are detected before vanilla assigns nodes to pooled blips.
// Refresh requests are handled in LateUpdate, never in the rendering loop.
[HarmonyPatch(typeof(uGUI_ResourceTracker), "UpdateBlips")]
internal static class MobileScannerTrackerUpdatePatch
{
    internal static void Prefix(uGUI_ResourceTracker __instance)
    {
        var state = MobileResourceScannerFeature.GetTrackerState(__instance);
        bool lingering = state.IsLingering(MobileResourceScannerFeature.Enabled, Time.time);
        if (state.Source != 0 && state.RefreshPending)
            __instance.gatherNextTick = true;
        else if (state.Source == 0 && !lingering && state.RestoreVanillaSchedule(__instance))
            __instance.gatherNextTick = true;

#if BELOWZERO
        var player = Player.main;
        bool mobileVisible = player != null && !player.cinematicModeActive && (state.Source != 0 || lingering);
        if (mobileVisible)
        {
            __instance.showGUI = true;
            if (__instance.mainCanvas != null && !__instance.mainCanvas.activeSelf)
                __instance.mainCanvas.SetActive(true);
            state.ForcedVisible = true;
        }
        else if (state.ForcedVisible)
        {
            bool vanillaVisible = __instance.showAll || uGUI_CameraDrone.main?.GetCamera() != null
                || Inventory.main?.equipment?.GetCount(TechType.MapRoomHUDChip) > 0;
            __instance.showGUI = vanillaVisible && player != null && !player.cinematicModeActive;
            __instance.mainCanvas?.SetActive(__instance.showGUI);
            state.ForcedVisible = false;
        }
#endif
    }
}

[HarmonyPatch(typeof(uGUI_ResourceTracker), "GatherScanned")]
internal static class MobileScannerTrackerGatherScannedPatch
{
    internal static bool Prefix(uGUI_ResourceTracker __instance)
    {
        var state = MobileResourceScannerFeature.GetTrackerState(__instance);
        if (state.Source != 0)
        {
            // Camera/resource-removal callbacks must not charge for another scan.
            // Only an actual handover or selection change requests this refresh.
            if (state.RefreshPending && MainCamera.camera != null)
            {
                state.RefreshPending = false;
                MobileResourceScannerFeature.GatherMobileNodes(__instance, __instance.nodes, __instance.techTypes);
            }
            return false;
        }
        if (state.IsLingering(MobileResourceScannerFeature.Enabled, Time.time)) return false;
        state.RestoreVanillaSchedule(__instance);
        return true;
    }
}

[HarmonyPatch(typeof(uGUI_ResourceTracker), "GatherNodes")]
internal static class MobileScannerTrackerGatherNodesPatch
{
    internal static bool Prefix(uGUI_ResourceTracker __instance)
    {
        var state = MobileResourceScannerFeature.GetTrackerState(__instance);
        if (state.Source != 0)
        {
            if (MainCamera.camera != null)
            {
                state.RefreshPending = false;
                MobileResourceScannerFeature.GatherMobileNodes(__instance, __instance.nodes, __instance.techTypes);
            }
            return false;
        }
        if (state.IsLingering(MobileResourceScannerFeature.Enabled, Time.time)) return false;
        state.RestoreVanillaSchedule(__instance);
        return true;
    }
}

[HarmonyPatch(typeof(uGUI_ResourceTracker), nameof(uGUI_ResourceTracker.OnResourceRemoved))]
internal static class MobileScannerTrackerResourceRemovedPatch
{
    internal static void Postfix(uGUI_ResourceTracker __instance, ResourceTrackerDatabase.ResourceInfo info)
    {
        if (!MobileResourceScannerFeature.Enabled || info == null || __instance == null) return;
        MobileScannerTrackerState.Get(__instance).RemoveResource(info, __instance.nodes);
    }
}
