namespace InferiusQoL;

using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using HarmonyLib;
using InferiusQoL.Config;
using InferiusQoL.Console;
using InferiusQoL.Features.BaseGlassHull;
using InferiusQoL.Features.Backpacks;
using InferiusQoL.Features.Batteries;
using InferiusQoL.Features.ExosuitSpeed;
#if SUBNAUTICA
using InferiusQoL.Features.ExosuitSonar;
#endif
using InferiusQoL.Features.EasySeeds;
using InferiusQoL.Features.Flares;
using InferiusQoL.Features.InventoryStacking;
using InferiusQoL.Features.InventoryViewer;
using InferiusQoL.Features.LockerMover;
using InferiusQoL.Features.MobileResourceScanner;
using InferiusQoL.Features.ScannerRoom;
#if SUBNAUTICA
using InferiusQoL.Features.SeamothTurbo;
#endif
using InferiusQoL.Features.TankWelder;
using InferiusQoL.Features.TeleportBeacon;
using InferiusQoL.Localization;
using InferiusQoL.Logging;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency(Nautilus.PluginInfo.PLUGIN_GUID, Nautilus.PluginInfo.PLUGIN_VERSION)]
[BepInIncompatibility("com.ahk1221.smlhelper")]
#if BELOWZERO
[BepInDependency(InferiusQoL.Features.SeatruckCharging.SeatruckChargingModules.SolarPluginId, BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency(InferiusQoL.Features.SeatruckCharging.SeatruckChargingModules.ThermalPluginId, BepInDependency.DependencyFlags.SoftDependency)]
#endif
#if SUBNAUTICA
[BepInProcess("Subnautica.exe")]
#elif BELOWZERO
[BepInProcess("SubnauticaZero.exe")]
#endif
public class Plugin : BaseUnityPlugin
{
    public const string HarmonyId = MyPluginInfo.PLUGIN_GUID;

    internal static Plugin Instance { get; private set; } = null!;
    internal static new ManualLogSource Logger { get; private set; } = null!;
    internal static Harmony Harmony { get; } = new Harmony(HarmonyId);

    internal static bool HasCustomizedStorage { get; private set; }
    internal static bool HasAdvancedInventory { get; private set; }
    internal static bool HasInventoryStacking { get; private set; }
    internal static bool HasBagEquipment { get; private set; }
    internal static bool HasSlotExtender { get; private set; }
    internal static bool HasEasyCraft { get; private set; }
    internal static bool HasRadialMenu { get; private set; }
    internal static bool HasTweaksAndFixes { get; private set; }
    internal static bool HasVisibleLockerInterior { get; private set; }
    internal static bool HasEasySeeds { get; private set; }

    private void Awake()
    {
        Instance = this;
        Logger = base.Logger;

        var cfg = InferiusConfig.Instance;
        cfg.Load();

        QoLLog.Initialize(Logger, cfg.Verbosity);
        QoLLog.Info(Category.Core, $"Loading {MyPluginInfo.PLUGIN_NAME} v{MyPluginInfo.PLUGIN_VERSION}");
        GameCompatibility.LogTargetAndGuards(cfg);
        QoLLog.Info(Category.Config, "Config loaded");

        L.LoadAll();
        QoLLog.Info(Category.Config, "Localization loaded");

        BaseGlassHullFeature.Init();
        EasySeedsInput.Register();
        MobileResourceScannerInput.Register();

#if SUBNAUTICA
        if (cfg.ScannerRoomDrillableScanEnabled)
            DrillableScanFeature.EnsureTimeCapsuleWorldEntity();
#endif

        ConsoleCommands.Register();
        QoLLog.Info(Category.Core, "Console commands registered");

        // Eager radial-menu detection: DetectExternalMods runs in Start(), but
        // tab registration in Awake needs to know whether to create tabs or
        // place upgrades directly in the root. Workbench without a radial menu
        // covers tabs. The eager check may not see every plugin, but radial menu
        // mods usually load early.
        HasRadialMenu = FindPlugin(new[] { "radialtabs", "radialcrafting", "bettercraftmenu", "guibetter" }, out var rmEarlyInfo);
        QoLLog.Info(Category.Core, $"Eager radial menu detection: {(HasRadialMenu ? rmEarlyInfo : "not found, will flatten Workbench tabs")}");

        // Register custom TechTypes in Awake, before the game creates the craft tree.
#if BELOWZERO
        InferiusQoL.Features.SeatruckCharging.SeatruckChargingModules.Register();
        InferiusQoL.Features.StasisRifle.StasisRifleFeature.Register();
#endif
#if SUBNAUTICA
        if (cfg.SeamothTurboEnabled)
            SeamothTurboItems.Register();

        if (cfg.ExosuitSpeedEnabled)
            ExosuitSpeedItems.Register();
#endif

        if (cfg.ExosuitJumpJetEnabled)
            ExosuitJumpJetModule.Register();

#if SUBNAUTICA
        if (cfg.ExosuitSonarEnabled)
            ExosuitSonarModule.Register();
#endif

        if (cfg.BackpacksEnabled && !HasBagEquipment)
        {
            // BagEquipment detection runs later in Start(), so register
            // optimistically here. If BagEquipment is detected later, our
            // backpacks still exist in the craft tree but do not apply because
            // InventoryResizePatch.ApplyTo gates them.
            BackpackItems.RegisterTabs();
            BackpackItems.Register();
        }

        if (cfg.TankWelderEnabled)
        {
            TankWelderItems.RegisterTabs();
            TankWelderItems.Register();
        }

        if (cfg.BatteryReworkEnabled)
        {
            BatteryItems.RegisterTabs();
            BatteryItems.Register();
        }

        if (cfg.TeleportBeaconEnabled)
        {
            TeleportBeaconSaveManager.Load();
            TeleportBeaconItem.Register();
            TeleportEfficiencyChips.Register();
        }

        if (cfg.MobileResourceScannerEnabled)
        {
            MobileResourceScannerFeature.Init();
            MobileResourceScannerItem.Register();
            MobileResourceScannerVehicleModule.Register();
        }

        if (cfg.LockerMoverEnabled)
        {
            LockerMoverFeature.Init();
        }

        if (cfg.InventoryViewerEnabled)
        {
            InventoryViewerFeature.Init();
        }

        // PrefabInfo.WithTechType registers English fallbacks. Restore the
        // language-file names and tooltips, including game-specific overrides.
        L.ApplyAll();
        QoLLog.Info(Category.Core, "Awake completed (external mod detection will run in Start())");
    }

    private void Update()
    {
        MobileResourceScannerFeature.Update();
    }

    private void Start()
    {
        // Start() runs after every other plugin's Awake(), so Chainloader.PluginInfos
        // is complete. Detection in Awake is incomplete because some plugins load later.
        DetectExternalMods();
        InferiusQoL.Features.AquariumBreeding.AquariumBreedingFeature.Init();
        DynamicScannerBlipsFeature.Init();
        FlareLifetimeFeature.Init();
        InventoryStackingFeature.Init();

        // Per-class try/catch instead of one large Harmony.PatchAll.
        // If one patch fails, such as when the target method does not exist,
        // the other patches still apply. Previously: one PatchAll -> one exception ->
        // the rest of the patches never ran -> later features could silently
        // miss their patches.
        int ok = 0, failed = 0;
        foreach (var type in typeof(Plugin).Assembly.GetTypes())
        {
            if (!type.IsClass) continue;
            if (!GameCompatibility.ShouldPatch(type))
                continue;
            if (!InventoryStackingFeature.IsEnabled
                && type.FullName?.StartsWith("InferiusQoL.Features.InventoryStacking.", System.StringComparison.Ordinal) == true)
                continue;

            try
            {
                var processor = Harmony.CreateClassProcessor(type);
                var patched = processor.Patch();
                if (patched != null && patched.Count > 0) ok++;
            }
            catch (System.Exception ex)
            {
                failed++;
                QoLLog.Error(Category.Core,
                    $"Harmony patch failed for {type.FullName}: {ex.Message}", ex);
            }
        }
        QoLLog.Info(Category.Core, $"Harmony patches applied (ok={ok}, failed={failed})");
        InventoryStackingFeature.AfterHarmonyPatched();
    }

    private static void DetectExternalMods()
    {
        HasCustomizedStorage = FindPlugin(new[] { "customizedstorage" }, out var csInfo);
        HasAdvancedInventory = FindPlugin(new[] { "advancedinventory" }, out var aiInfo);
        HasInventoryStacking = FindPlugin(new[] { "mades.redo.inventorystacking", "mr_inventorystacking", "inventory stacking" }, out var stackInfo);
        HasBagEquipment = FindPlugin(new[] { "bagequipment" }, out var beInfo);
        HasSlotExtender = FindPlugin(new[] { "slotextender" }, out var seInfo);
        HasEasyCraft = FindPlugin(new[] { "easycraft" }, out var ecInfo);
        HasRadialMenu = FindPlugin(new[] { "radialtabs", "radialcrafting", "bettercraftmenu", "guibetter" }, out var rmInfo);
        HasTweaksAndFixes = FindPlugin(new[] { "tweaksandfixes", "tweaks and fixes" }, out var tfInfo);
        HasVisibleLockerInterior = FindPlugin(new[] { "visiblelockerinterior", "visible locker interior", "com.russjudge.visiblelockerinterior" }, out var vliInfo);
        HasEasySeeds = FindPlugin(new[] { "easyseeds", "com.uhm029.subnautica.easyseeds" }, out var esInfo);

        LogDetection("CustomizedStorage", "locker resize", HasCustomizedStorage, csInfo);
        LogDetection("AdvancedInventory", "scrollable container", HasAdvancedInventory, aiInfo);
        LogDetection("MR_InventoryStacking", "inventory stacking", HasInventoryStacking, stackInfo);
        LogDetection("BagEquipment", "backpacks", HasBagEquipment, beInfo);
        LogDetection("VisibleLockerInterior", "locker interior", HasVisibleLockerInterior, vliInfo);
        QoLLog.Info(Category.Core, HasTweaksAndFixes
            ? $"Tweaks and Fixes detected: {tfInfo} - CoralShellRegen will preserve its dead-coral semantics."
            : "Tweaks and Fixes not detected - CoralShellRegen will emulate dead-coral health and bleaching.");
        // EasyCraft: we have our own port (AutoCraft). If the original EasyCraft
        // is installed, warn the user that they should uninstall the original.
        if (HasEasyCraft)
            QoLLog.Warning(Category.Core,
                $"Original EasyCraft detected: {ecInfo}. Our AutoCraft is an EasyCraft port - "
                + "uninstall the original EasyCraft so the patches do not conflict.");
        else
            QoLLog.Info(Category.Core, "EasyCraft not detected (our AutoCraft port is active).");
        if (HasEasySeeds)
            QoLLog.Warning(Category.Core,
                $"Original EasySeeds detected: {esInfo}. Our Easy Seeds feature is native now - "
                + "uninstall EasySeeds.dll so the reticle prompts and harvest handlers do not conflict.");
        else
            QoLLog.Info(Category.Core, "EasySeeds not detected (our Easy Seeds port is active).");
        if (HasSlotExtender)
            QoLLog.Info(Category.Core, $"SlotExtender detected: {seInfo} - extra Chip slots available for backpacks.");
        else
            QoLLog.Info(Category.Core, "SlotExtender not detected - backpack will occupy your single vanilla Chip slot (trade-off with Compass).");
    }

    private static bool FindPlugin(string[] needles, out string info)
    {
        foreach (var kvp in Chainloader.PluginInfos)
        {
            var guid = kvp.Key?.ToLowerInvariant() ?? "";
            var meta = kvp.Value?.Metadata;
            var name = meta?.Name?.ToLowerInvariant() ?? "";
            var asmName = kvp.Value?.Instance?.GetType().Assembly.GetName().Name?.ToLowerInvariant() ?? "";
            foreach (var needle in needles)
            {
                var n = needle.ToLowerInvariant();
                if (guid.Contains(n) || name.Contains(n) || asmName.Contains(n))
                {
                    info = $"{meta?.Name} (guid={kvp.Key}) v{meta?.Version}";
                    return true;
                }
            }
        }
        info = "";
        return false;
    }

    private static void LogDetection(string label, string featureDesc, bool found, string info)
    {
        if (found)
            QoLLog.Warning(Category.Core,
                $"{label} detected: {info} -> our {featureDesc} feature will not enable (conflict).");
        else
            QoLLog.Info(Category.Core, $"{label} not detected.");
    }
}
