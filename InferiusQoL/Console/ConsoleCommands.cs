namespace InferiusQoL.Console;

using System.Text;
using InferiusQoL.Config;
using InferiusQoL.Features.Batteries;
using InferiusQoL.Features.LockerInterior;
using InferiusQoL.Features.TeleportBeacon;
using InferiusQoL.Localization;
using InferiusQoL.Logging;
using Nautilus.Commands;
using Nautilus.Handlers;

public static class ConsoleCommands
{
    public static void Register()
    {
        ConsoleCommandsHandler.RegisterConsoleCommands(typeof(ConsoleCommands));
    }

    [ConsoleCommand("qol_apply")]
    public static string QolApply()
    {
        InferiusQoL.Features.InventoryResize.InventoryResizePatch.ApplyRuntime();
        BatteryItems.ApplyRuntime();
        LockerInteriorFeature.ApplyRuntime();
        return L.Get("InferiusQoL.Console.Applied");
    }

    [ConsoleCommand("qol_status")]
    public static string QolStatus()
    {
        var c = InferiusConfig.Instance;
        var sb = new StringBuilder();
        sb.AppendLine(L.Get("InferiusQoL.Status.Header", MyPluginInfo.PLUGIN_VERSION));
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusGameTarget", GameCompatibility.GameName));
        sb.AppendLine($"  {L.Get("InferiusQoL.Status.Verbosity", QoLLog.CurrentVerbosity)}");
        sb.AppendLine($"  {L.Get("InferiusQoL.Status.CustomizedStorage", Plugin.HasCustomizedStorage)}");
        sb.AppendLine($"  {L.Get("InferiusQoL.Status.AdvancedInventory", Plugin.HasAdvancedInventory)}");
        sb.AppendLine($"  {L.Get("InferiusQoL.Status.InventoryStackingExternal", Plugin.HasInventoryStacking)}");
        sb.AppendLine($"  {L.Get("InferiusQoL.Status.BagEquipment", Plugin.HasBagEquipment)}");
        sb.AppendLine($"  {L.Get("InferiusQoL.Status.EasyCraft", Plugin.HasEasyCraft)}");
        sb.AppendLine($"  {L.Get("InferiusQoL.Status.VisibleLockerInteriorExternal", Plugin.HasVisibleLockerInterior)}");
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusSlotExtender", Plugin.HasSlotExtender));
        sb.AppendLine(L.Get("InferiusQoL.Status.Features"));
#if BELOWZERO
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusStasisRifle", OnOff(InferiusQoL.Features.StasisRifle.StasisRifleFeature.Registered)));
#endif
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusAquarium", (InferiusQoL.Features.AquariumBreeding.AquariumBreedingFeature.External ? L.Get("InferiusQoL.Console.ExternalMod") : OnOff(InferiusQoL.Features.AquariumBreeding.AquariumBreedingFeature.Active)), InferiusQoL.Features.AquariumBreeding.AquariumBreedingFeature.IntervalSeconds / 60d));
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusInventory", L.Get("InferiusQoL.Status.InventoryResize"), OnOff(c.InventoryResizeEnabled), c.InventoryExtraRows, c.InventoryExtraCols));
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusScrollable", L.Get("InferiusQoL.Status.ScrollableInventory"), FeatureState(GameFeature.ScrollableInventory, !Plugin.HasAdvancedInventory), c.ScrollableInventoryMaxVisibleRows));
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusStacking", L.Get("InferiusQoL.Status.InventoryStacking"), FeatureState(GameFeature.InventoryStacking, c.InventoryStackingEnabled), c.InventoryStackingMaxStackSize));
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusLocker", L.Get("InferiusQoL.Status.LockerResize"), OnOff(c.LockerResizeEnabled), LockerResizeDetails(c)));
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusLockerInterior", L.Get("InferiusQoL.Status.LockerInterior"), (Plugin.HasVisibleLockerInterior ? L.Get("InferiusQoL.Console.ExternalLockerInterior") : OnOff(c.LockerInteriorEnabled)), c.LockerInteriorBrightnessPercent));
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusGlass", L.Get("InferiusQoL.Status.BaseGlass"), c.BaseGlassHullPenaltyPercent));
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusBackpacks", L.Get("InferiusQoL.Status.Backpacks"), FeatureState(GameFeature.Backpacks, c.BackpacksEnabled), c.BackpackSmallRows, c.BackpackMediumRows, c.BackpackLargeRows));
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusTurbo", L.Get("InferiusQoL.Status.SeamothTurbo"), FeatureState(GameFeature.SeamothTurbo, c.SeamothTurboEnabled), c.SeamothTurboMK1SpeedMultiplier, c.SeamothTurboMK1EnergyMultiplier, c.SeamothTurboMK2SpeedMultiplier, c.SeamothTurboMK2EnergyMultiplier, c.SeamothTurboMK3SpeedMultiplier, c.SeamothTurboMK3EnergyMultiplier));
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusPrawnSpeed", L.Get("InferiusQoL.Status.ExosuitSpeed"), FeatureState(GameFeature.ExosuitSpeed, c.ExosuitSpeedEnabled), c.ExosuitSpeedMK1Multiplier, c.ExosuitSpeedMK1EnergyMultiplier, c.ExosuitSpeedMK2Multiplier, c.ExosuitSpeedMK2EnergyMultiplier, c.ExosuitSpeedMK3Multiplier, c.ExosuitSpeedMK3EnergyMultiplier));
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusPrawnJets", L.Get("InferiusQoL.Status.ExosuitJumpJet"), OnOff(c.ExosuitJumpJetEnabled), c.ExosuitJumpJetHoverMultiplier, c.ExosuitJumpJetImpulseMultiplier, c.ExosuitJumpJetAirControlMultiplier, c.ExosuitJumpJetThrustDrainMultiplier));
        sb.AppendLine($"  {L.Get("InferiusQoL.Status.ExosuitSonar"),-18} {FeatureState(GameFeature.ExosuitSonar, c.ExosuitSonarEnabled)}");
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusRetriever", L.Get("InferiusQoL.Status.Retriever"), OnOff(c.RetrieverEnabled), c.RetrieverActionCostJoules, c.RetrieverMinBasePowerPercent));
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusTanks", L.Get("InferiusQoL.Status.TankWelder"), FeatureState(GameFeature.TankWelder, c.TankWelderEnabled), c.TankWelderT1Multiplier, c.TankWelderT2Multiplier, c.TankWelderT3Multiplier, c.TankWelderT4Multiplier));
        sb.AppendLine($"  {L.Get("InferiusQoL.Status.BatteryRework"),-18} {OnOff(c.BatteryReworkEnabled)} (RB{c.ReinforcedBatteryCapacity}/RPC{c.ReinforcedPowerCellCapacity}/HB{c.HyperBatteryCapacity}/HPC{c.HyperPowerCellCapacity})");
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusTeleport", L.Get("InferiusQoL.Status.TeleportBeacon"), OnOff(c.TeleportBeaconEnabled), c.TeleportSourceCostJoules, c.TeleportTargetCostJoules, c.TeleportCooldownSeconds, c.TeleportMinBasePowerPercent));
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusMover", L.Get("InferiusQoL.Status.LockerMover"), OnOff(c.LockerMoverEnabled), c.LockerMoverKey, (InferiusQoL.Features.LockerMover.LockerMoverClipboard.HasContent ? L.Get("InferiusQoL.Console.ClipboardContents", InferiusQoL.Features.LockerMover.LockerMoverClipboard.ItemCount, Language.main.Get(InferiusQoL.Features.LockerMover.LockerMoverClipboard.SourceTechType)) : L.Get("InferiusQoL.Console.Empty"))));
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusAutoCraft", L.Get("InferiusQoL.Status.AutoCraft"), OnOff(c.AutoCraftEnabled), Language.main.Get(c.AutoCraftUseStorage), Language.main.Get(c.AutoCraftReturnSurplus), OnOff(c.AutoCraftBetterTooltips)));
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusViewer", L.Get("InferiusQoL.Status.InventoryViewer"), OnOff(c.InventoryViewerEnabled), c.InventoryViewerKey, c.InventoryViewerRangeMeters));
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusOxygen", L.Get("InferiusQoL.Status.OxygenRefill"), OnOff(c.OxygenRefillEnabled), c.OxygenRefillRate));
        sb.AppendLine($"  {L.Get("InferiusQoL.Status.ScannerRoom"),-18} {OnOff(c.ScannerRoomDrillableScanEnabled)} ({(GameCompatibility.SupportsTimeCapsules ? L.Get("InferiusQoL.Console.DrillablesTimeCapsules") : L.Get("InferiusQoL.Console.Drillables"))})");
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusScanner", FeatureState(GameFeature.MobileResourceScanner, c.MobileResourceScannerEnabled)));
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusBlips", (InferiusQoL.Features.ScannerRoom.DynamicScannerBlipsFeature.External ? L.Get("InferiusQoL.Console.ExternalMod") : OnOff(InferiusQoL.Features.ScannerRoom.DynamicScannerBlipsFeature.Active))));
#if BELOWZERO
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusSolar", (InferiusQoL.Features.SeatruckCharging.SeatruckChargingModules.ExternalSolar ? L.Get("InferiusQoL.Console.ExternalMod") : OnOff(c.SeatruckSolarChargingEnabled)), c.SeatruckSolarChargePercent, UnityEngine.Mathf.Clamp(c.SeatruckSolarChargePercent, 0, 200) / 100f));
        sb.AppendLine(L.Get("InferiusQoL.Console.StatusThermal", (InferiusQoL.Features.SeatruckCharging.SeatruckChargingModules.ExternalThermal ? L.Get("InferiusQoL.Console.ExternalMod") : OnOff(c.SeatruckThermalChargingEnabled)), c.SeatruckThermalChargePercent, UnityEngine.Mathf.Clamp(c.SeatruckThermalChargePercent, 0, 200) / 100f * InferiusQoL.Features.SeatruckCharging.SeatruckChargingBehaviour.ThermalMaxChargePerSecond));
#endif
        return sb.ToString();
    }

    [ConsoleCommand("qol_log_level")]
    public static string QolLogLevel(string level = "")
    {
        if (string.IsNullOrEmpty(level))
            return L.Get("InferiusQoL.Console.LogLevelCurrent", QoLLog.CurrentVerbosity);

        QoLLog.SetVerbosity(level);
        return L.Get("InferiusQoL.Console.LogLevelSet", QoLLog.CurrentVerbosity);
    }

    [ConsoleCommand("qol_retriever_rescan")]
    public static string QolRetrieverRescan() => L.Get("InferiusQoL.Console.NotImplemented", "retriever");

    [ConsoleCommand("qol_retriever_dump")]
    public static string QolRetrieverDump() => L.Get("InferiusQoL.Console.NotImplemented", "retriever");

    [ConsoleCommand("qol_seamoth_boost_state")]
    public static string QolSeamothBoostState() =>
        GameCompatibility.IsFeatureSupported(GameFeature.SeamothTurbo)
            ? L.Get("InferiusQoL.Console.NotImplemented", "seamoth_turbo")
            : L.Get("InferiusQoL.Console.SeamothUnavailable");

    [ConsoleCommand("qol_teleport_list")]
    public static string QolTeleportList()
    {
        var sb = new StringBuilder();
        var beacons = TeleportBeaconBehavior.All.FindAll(b => b != null && b.IsUsable);
        if (beacons.Count == 0)
            return L.Get("InferiusQoL.Console.NoBeacons");

        sb.AppendLine(L.Get("InferiusQoL.Console.StatusBeaconList", beacons.Count));
        foreach (var beacon in beacons)
        {
            var position = beacon.transform.position;
            var chip = beacon.Data.efficiencyTier > 0 ? $"MK{beacon.Data.efficiencyTier}" : L.Get("InferiusQoL.Console.None");
            sb.AppendLine(L.Get("InferiusQoL.Console.StatusBeaconEntry", beacon.Data.name, beacon.Id, position.x, position.y, position.z, chip));
        }
        return sb.ToString();
    }

    private static string OnOff(bool v) => v ? L.Get("InferiusQoL.On") : L.Get("InferiusQoL.Off");

    private static string FeatureState(GameFeature feature, bool enabled) =>
        GameCompatibility.IsFeatureSupported(feature)
            ? OnOff(enabled)
            : L.Get("InferiusQoL.Console.UnavailableBZ");

    private static string LockerResizeDetails(InferiusConfig config) =>
        GameCompatibility.IsBelowZero
            ? L.Get("InferiusQoL.Console.LockersBZ", config.LockerWidth, config.LockerHeight, config.WallLockerWidth, config.WallLockerHeight)
            : L.Get("InferiusQoL.Console.LockersSN", config.LockerWidth, config.LockerHeight, config.WallLockerWidth, config.WallLockerHeight, config.CyclopsLockerWidth, config.CyclopsLockerHeight);
}
