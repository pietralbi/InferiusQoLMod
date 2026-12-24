namespace InferiusQoL.Config;

using InferiusQoL.Logging;
using InferiusQoL.Features.InventoryStacking;
using Nautilus.Handlers;
using Nautilus.Json;
using Nautilus.Options;
using Nautilus.Options.Attributes;
using Newtonsoft.Json;
#if BELOWZERO
using UnityEngine;
#endif

// LoadOn intentionally omits MenuOpened: reloading every time the menu opened
// caused sliders to disappear because of an incompatibility with our field count.
// Load runs only once at startup, manually via .Load() in Plugin.Awake, and the
// config file updates only on SaveOn.ChangeValue / SaveGame.
[Menu(MyPluginInfo.PLUGIN_NAME,
    SaveOn = MenuAttribute.SaveEvents.ChangeValue | MenuAttribute.SaveEvents.SaveGame)]
public class InferiusConfig : ConfigFile
{
    private const string RequiresReloadTooltip = "Requires reload";
#if BELOWZERO
    private const string ScannerRoomFeatureLabel = "Scanner room drillable deposits";
#else
    private const string ScannerRoomFeatureLabel = "Scanner room drillables and time capsules";
#endif

    // =====================================================================
    // General
    // =====================================================================

    [Choice("Debug verbosity", new[] { "None", "Info", "Debug", "Trace" }, Tooltip = RequiresReloadTooltip, Order = 0)]
    public string Verbosity = "Info";

    // =====================================================================
    // Player inventory
    // =====================================================================

    [Toggle("Enlarge player inventory", Order = 100)]
    public bool InventoryResizeEnabled = true;

    [Slider("  Extra rows", 0, 6, DefaultValue = 0, Step = 1, Order = 101)]
    public int InventoryExtraRows = 0;

    [Slider("  Extra columns", 0, 4, DefaultValue = 0, Step = 1, Order = 102)]
    public int InventoryExtraCols = 0;

    [Slider("  ScrollableInventory max visible rows", 4, 12, DefaultValue = 8, Step = 1, Order = 103)]
    public int ScrollableInventoryMaxVisibleRows = 8;

    [Toggle("Enable inventory stacking", Tooltip = RequiresReloadTooltip, Order = 150)]
    public bool InventoryStackingEnabled = true;

    [Slider("  Max stack size", 2, 100, DefaultValue = 5, Step = 1, Order = 151)]
    public int InventoryStackingMaxStackSize = 5;

    [Slider("  Split merge protection (seconds)", 2f, 60f, DefaultValue = 10f, Step = 1f, Order = 152)]
    public float InventoryStackingSplitMergeProtectionSeconds = 10f;

    [Choice("  Split stack modifier", new[] { "LeftAlt", "RightAlt", "LeftControl", "RightControl", "LeftShift", "RightShift" }, Order = 153)]
    public string InventoryStackingSplitPromptKey = "LeftAlt";

    [Choice("  Move half-stack modifier", new[] { "LeftControl", "RightControl", "LeftAlt", "RightAlt", "LeftShift", "RightShift" }, Order = 154)]
    public string InventoryStackingMoveHalfKey = "LeftControl";

    [Choice("  Merge matching stacks modifier", new[] { "LeftShift", "RightShift", "LeftAlt", "RightAlt", "LeftControl", "RightControl" }, Order = 155)]
    public string InventoryStackingMergeAllKey = "LeftShift";

    [Toggle("  Consumables stackable", Order = 156)]
    public bool InventoryStackingConsumablesStackable = true;

    [Toggle("  First aid kits stackable", Order = 157)]
    public bool InventoryStackingFirstAidKitsStackable = true;

    [Toggle("  Vehicle upgrades stackable", Order = 158)]
    public bool InventoryStackingVehicleUpgradesStackable = false;

    [Button("  Restore stacking from backup (up to 100 saves)", Order = 159)]
    public void RestoreInventoryStackingFromBackup(ButtonClickedEventArgs e)
    {
        StackRestorePreviewUi.TryShow();
    }

    // =====================================================================
    // Locker resize
    // =====================================================================

    [Toggle("Bigger locker capacity", Order = 200)]
    public bool LockerResizeEnabled = true;

    [Toggle("Visible locker interiors", Order = 201)]
    public bool LockerInteriorEnabled = true;

    [Slider("  Visible locker brightness (%)", 50, 500, DefaultValue = 150, Step = 5, Order = 202)]
    public int LockerInteriorBrightnessPercent = 150;

    [Slider("  Locker width (cols)", 4, 12, DefaultValue = 6, Step = 1, Order = 203)]
    public int LockerWidth = 6;

    [Slider("  Locker height (rows)", 4, 16, DefaultValue = 8, Step = 1, Order = 204)]
    public int LockerHeight = 8;

    [Slider("  Wall locker width", 2, 5, DefaultValue = 4, Step = 1, Order = 205)]
    public int WallLockerWidth = 4;

    [Slider("  Wall locker height", 2, 7, DefaultValue = 5, Step = 1, Order = 206)]
    public int WallLockerHeight = 5;

    [Slider("  Waterproof locker width", 3, 8, DefaultValue = 5, Step = 1, Order = 207)]
    public int WaterproofLockerWidth = 5;

    [Slider("  Waterproof locker height", 4, 10, DefaultValue = 7, Step = 1, Order = 208)]
    public int WaterproofLockerHeight = 7;

#if SUBNAUTICA
    [Slider("  Carryall width", 2, 6, DefaultValue = 3, Step = 1, Order = 209)]
#endif
    public int CarryallWidth = 3;

#if SUBNAUTICA
    [Slider("  Carryall height", 3, 8, DefaultValue = 6, Step = 1, Order = 210)]
#endif
    public int CarryallHeight = 6;

    [Slider("  Vehicle storage width", 4, 8, DefaultValue = 5, Step = 1, Order = 211)]
    public int VehicleStorageWidth = 5;

    [Slider("  Vehicle storage height", 4, 8, DefaultValue = 6, Step = 1, Order = 212)]
    public int VehicleStorageHeight = 6;

#if SUBNAUTICA
    [Slider("  Cyclops locker width", 2, 8, DefaultValue = 4, Step = 1, Order = 213)]
#endif
    public int CyclopsLockerWidth = 4;

#if SUBNAUTICA
    [Slider("  Cyclops locker height", 2, 10, DefaultValue = 5, Step = 1, Order = 214)]
#endif
    public int CyclopsLockerHeight = 5;

#if BELOWZERO
    [Slider("  Seatruck 4×3 locker width", 4, 8, DefaultValue = 4, Step = 1, Order = 213)]
    public int SeatruckLocker4x3Width = 4;

    [Slider("  Seatruck 4×3 locker height", 3, 10, DefaultValue = 3, Step = 1, Order = 214)]
    public int SeatruckLocker4x3Height = 3;

    [Slider("  Seatruck 3×5 locker width", 3, 8, DefaultValue = 3, Step = 1, Order = 215)]
    public int SeatruckLocker3x5Width = 3;

    [Slider("  Seatruck 3×5 locker height", 5, 10, DefaultValue = 5, Step = 1, Order = 216)]
    public int SeatruckLocker3x5Height = 5;

    [Slider("  Seatruck 6×3 locker width", 6, 8, DefaultValue = 6, Step = 1, Order = 217)]
    public int SeatruckLocker6x3Width = 6;

    [Slider("  Seatruck 6×3 locker height", 3, 10, DefaultValue = 3, Step = 1, Order = 218)]
    public int SeatruckLocker6x3Height = 3;

    [Slider("  Seatruck 6×2 locker width (Fabricator Module)", 6, 8, DefaultValue = 6, Step = 1, Order = 219)]
    public int SeatruckLocker6x2Width = 6;

    [Slider("  Seatruck 6×2 locker height (Fabricator Module)", 2, 10, DefaultValue = 2, Step = 1, Order = 220)]
    public int SeatruckLocker6x2Height = 2;
#endif

    // =====================================================================
    // Base glass integrity
    // =====================================================================

    [Slider("Glass hull penalty (%)", 0, 100, DefaultValue = 50, Step = 1, Order = 250)]
    public int BaseGlassHullPenaltyPercent = 50;

    [JsonIgnore] public float BaseGlassHullPenaltyMultiplier => BaseGlassHullPenaltyPercent / 100f;

    // =====================================================================
    // Coral regeneration
    // =====================================================================

    [Slider("Coral shell plate regrowth (days)", 1, 10, DefaultValue = 3, Step = 1, Order = 275)]
    public int CoralShellPlateRegrowthDays = 3;

#if BELOWZERO
    [Toggle("Unlimited table coral harvesting", Tooltip = "Knife Shelf Coral and Coral Bridges for one Table Coral Sample per hit, without damaging or depleting them.", Order = 276)]
    public bool TableCoralHarvestEnabled = true;

    [Toggle("Renewable ion cubes", Tooltip = "The western Arctic Spires deposit regrows after mining. Reload your save to apply changes.", Order = 277)]
    public bool RenewableIonCubesEnabled = true;
#endif

    // =====================================================================
    // Aquarium breeding
    // =====================================================================

    [Toggle("Aquarium breeding", Tooltip = "Small aquariums breed one fish per same-species pair at the configured interval, staggered by species, while space is available.", Order = 280)]
    public bool AquariumBreedingEnabled = true;

    [Slider("  Breeding interval (game minutes)", 5, 100, DefaultValue = 20, Step = 5, Tooltip = "20 game minutes = 1 in-game day, matching the default Alien Containment egg hatch time. Range: 0.25 to 5 days. Changes reschedule the next breeding; no reload required.", Order = 281)]
    public int AquariumBreedingMinutes = 20;

    // =====================================================================
    // Restored Below Zero tools
    // =====================================================================

#if BELOWZERO
    [Toggle("Enable stasis rifle", Tooltip = RequiresReloadTooltip, Order = 290)]
    public bool StasisRifleEnabled = true;
#endif

    // =====================================================================
    // Backpacks
    // =====================================================================

    [Toggle("Enable backpacks", Tooltip = RequiresReloadTooltip, Order = 300)]
    public bool BackpacksEnabled = true;

    [Slider("  Small backpack extra rows", 1, 4, DefaultValue = 1, Step = 1, Order = 301)]
    public int BackpackSmallRows = 1;

    [Slider("  Medium backpack extra rows", 1, 6, DefaultValue = 2, Step = 1, Order = 302)]
    public int BackpackMediumRows = 2;

    [Slider("  Large backpack extra rows", 1, 8, DefaultValue = 3, Step = 1, Order = 303)]
    public int BackpackLargeRows = 3;

    // =====================================================================
    // Seamoth turbo
    // =====================================================================

#if SUBNAUTICA
    [Toggle("Enable Seamoth Turbo modules", Tooltip = RequiresReloadTooltip, Order = 400)]
#endif
    public bool SeamothTurboEnabled = true;

    // Integer percentage to avoid Nautilus float serialization bug. 100 = 1.00x.
#if SUBNAUTICA
    [Slider("  MK1 speed (%)", 100, 500, DefaultValue = 150, Step = 5, Order = 401)]
#endif
    public int SeamothTurboMK1SpeedPercent = 150;

#if SUBNAUTICA
    [Slider("  MK1 energy drain (%)", 100, 1500, DefaultValue = 300, Step = 25, Order = 402)]
#endif
    public int SeamothTurboMK1EnergyPercent = 300;

#if SUBNAUTICA
    [Slider("  MK2 speed (%)", 100, 600, DefaultValue = 200, Step = 10, Order = 403)]
#endif
    public int SeamothTurboMK2SpeedPercent = 200;

#if SUBNAUTICA
    [Slider("  MK2 energy drain (%)", 100, 2000, DefaultValue = 600, Step = 25, Order = 404)]
#endif
    public int SeamothTurboMK2EnergyPercent = 600;

#if SUBNAUTICA
    [Slider("  MK3 speed (%)", 100, 700, DefaultValue = 250, Step = 10, Order = 405)]
#endif
    public int SeamothTurboMK3SpeedPercent = 250;

#if SUBNAUTICA
    [Slider("  MK3 energy drain (%)", 100, 3500, DefaultValue = 1000, Step = 50, Order = 406)]
#endif
    public int SeamothTurboMK3EnergyPercent = 1000;

#if SUBNAUTICA
    [Slider("  Surface falloff distance (m)", 0, 60, DefaultValue = 30, Step = 1, Order = 407)]
#endif
    public int SeamothTurboSurfaceFalloffMeters = 30;

    [JsonIgnore] public float SeamothTurboMK1SpeedMultiplier => SeamothTurboMK1SpeedPercent / 100f;
    [JsonIgnore] public float SeamothTurboMK1EnergyMultiplier => SeamothTurboMK1EnergyPercent / 100f;
    [JsonIgnore] public float SeamothTurboMK2SpeedMultiplier => SeamothTurboMK2SpeedPercent / 100f;
    [JsonIgnore] public float SeamothTurboMK2EnergyMultiplier => SeamothTurboMK2EnergyPercent / 100f;
    [JsonIgnore] public float SeamothTurboMK3SpeedMultiplier => SeamothTurboMK3SpeedPercent / 100f;
    [JsonIgnore] public float SeamothTurboMK3EnergyMultiplier => SeamothTurboMK3EnergyPercent / 100f;

    // =====================================================================
    // Exosuit speed
    // =====================================================================

#if SUBNAUTICA
    [Toggle("Enable Prawn Suit Speed modules", Tooltip = RequiresReloadTooltip, Order = 450)]
#endif
    public bool ExosuitSpeedEnabled = true;

    // Passive speed and energy multipliers. Installed modules stack additively by bonus.
#if SUBNAUTICA
    [Slider("  Prawn MK1 speed (%)", 100, 500, DefaultValue = 125, Step = 5, Order = 451)]
#endif
    public int ExosuitSpeedMK1Percent = 125;

#if SUBNAUTICA
    [Slider("  Prawn MK1 energy drain (%)", 100, 1000, DefaultValue = 175, Step = 25, Order = 452)]
#endif
    public int ExosuitSpeedMK1EnergyPercent = 175;

#if SUBNAUTICA
    [Slider("  Prawn MK2 speed (%)", 100, 600, DefaultValue = 145, Step = 5, Order = 453)]
#endif
    public int ExosuitSpeedMK2Percent = 145;

#if SUBNAUTICA
    [Slider("  Prawn MK2 energy drain (%)", 100, 1500, DefaultValue = 250, Step = 25, Order = 454)]
#endif
    public int ExosuitSpeedMK2EnergyPercent = 250;

#if SUBNAUTICA
    [Slider("  Prawn MK3 speed (%)", 100, 700, DefaultValue = 165, Step = 5, Order = 455)]
#endif
    public int ExosuitSpeedMK3Percent = 165;

#if SUBNAUTICA
    [Slider("  Prawn MK3 energy drain (%)", 100, 2000, DefaultValue = 350, Step = 25, Order = 456)]
#endif
    public int ExosuitSpeedMK3EnergyPercent = 350;

    [JsonIgnore] public float ExosuitSpeedMK1Multiplier => ExosuitSpeedMK1Percent / 100f;
    [JsonIgnore] public float ExosuitSpeedMK2Multiplier => ExosuitSpeedMK2Percent / 100f;
    [JsonIgnore] public float ExosuitSpeedMK3Multiplier => ExosuitSpeedMK3Percent / 100f;
    [JsonIgnore] public float ExosuitSpeedMK1EnergyMultiplier => ExosuitSpeedMK1EnergyPercent / 100f;
    [JsonIgnore] public float ExosuitSpeedMK2EnergyMultiplier => ExosuitSpeedMK2EnergyPercent / 100f;
    [JsonIgnore] public float ExosuitSpeedMK3EnergyMultiplier => ExosuitSpeedMK3EnergyPercent / 100f;

    // =====================================================================
    // Exosuit upgraded jump jets
    // =====================================================================

    [Toggle("Enable Prawn Suit Jump Jet Upgrade MK2", Tooltip = RequiresReloadTooltip, Order = 470)]
    public bool ExosuitJumpJetEnabled = true;

    // BZ has no passive Speed modules; compensate with stronger standalone lift.
#if BELOWZERO
    private const int DefaultJumpJetHoverPercent = 130;
    private const int DefaultJumpJetThrustDrainPercent = 150;
#else
    private const int DefaultJumpJetHoverPercent = 120;
    private const int DefaultJumpJetThrustDrainPercent = 175;
#endif

    [Slider("  Upgraded jet hover force (%)", 100, 250, DefaultValue = DefaultJumpJetHoverPercent, Step = 5, Order = 471)]
    public int ExosuitJumpJetHoverPercent = DefaultJumpJetHoverPercent;

    [Slider("  Upgraded jet jump force (%)", 100, 300, DefaultValue = 140, Step = 5, Order = 472)]
    public int ExosuitJumpJetImpulsePercent = 140;

    [Slider("  Upgraded jet air control (%)", 100, 250, DefaultValue = 150, Step = 5, Order = 473)]
    public int ExosuitJumpJetAirControlPercent = 150;

    [Slider("  Upgraded jet thrust drain (%)", 100, 600, DefaultValue = DefaultJumpJetThrustDrainPercent, Step = 25, Order = 474)]
    public int ExosuitJumpJetThrustDrainPercent = DefaultJumpJetThrustDrainPercent;

    [JsonIgnore] public float ExosuitJumpJetHoverMultiplier => ExosuitJumpJetHoverPercent / 100f;
    [JsonIgnore] public float ExosuitJumpJetImpulseMultiplier => ExosuitJumpJetImpulsePercent / 100f;
    [JsonIgnore] public float ExosuitJumpJetAirControlMultiplier => ExosuitJumpJetAirControlPercent / 100f;
    [JsonIgnore] public float ExosuitJumpJetThrustDrainMultiplier => ExosuitJumpJetThrustDrainPercent / 100f;

    // =====================================================================
    // Exosuit sonar
    // =====================================================================

    [Toggle("Enable Sonar Module", Tooltip = RequiresReloadTooltip, Order = 480)]
    public bool ExosuitSonarEnabled = true;

    // =====================================================================
    // Seatruck charging (Below Zero only)
    // =====================================================================

#if BELOWZERO
    [Toggle("Enable Seatruck Solar Charger Module", Tooltip = "Recharges in sunlight, fading to zero at 200 m. Does not stack. Standalone Seatruck Solar takes precedence if installed.", Order = 490)]
    public bool SeatruckSolarChargingEnabled = true;

    [Slider("  Solar charge rate (%)", 0, 200, DefaultValue = 100, Step = 10, Tooltip = "100% = up to 1 energy/s at the surface in full sunlight.", Order = 491)]
    public int SeatruckSolarChargePercent = 100;

    [Toggle("Enable Seatruck Thermal Reactor Module", Tooltip = "Uses the Cyclops temperature curve from 30 to 60 C, scaled to Seatruck power capacity. Does not stack. Standalone Seatruck Thermal takes precedence if installed.", Order = 492)]
    public bool SeatruckThermalChargingEnabled = true;

    [Slider("  Thermal charge rate (%)", 0, 200, DefaultValue = 100, Step = 10, Tooltip = "100% = up to 0.5 energy/s at 60 C or hotter, matching Cyclops percentage recharge with standard cells.", Order = 493)]
    public int SeatruckThermalChargePercent = 100;
#endif

    // =====================================================================
    // Retriever
    // =====================================================================

    [Toggle("Enable Retriever terminal", Order = 500)]
    public bool RetrieverEnabled = true;

    [Slider("  Cost per retrieval (J)", 0, 50, DefaultValue = 5, Step = 1, Order = 501)]
    public int RetrieverActionCostJoules = 5;

    [Slider("  Min base power (%)", 0, 100, DefaultValue = 20, Step = 5, Order = 502)]
    public int RetrieverMinBasePowerPercent = 20;

    // =====================================================================
    // Tank Welder
    // =====================================================================

    [Toggle("Enable Tank Welder", Tooltip = RequiresReloadTooltip, Order = 700)]
    public bool TankWelderEnabled = true;

    // Percentage of the two donor Ultra High Capacity Tanks' combined 360 oxygen.
    // Keep the existing percentage semantics so saved custom values remain valid.
    [Slider("  Tier 1 multiplier (%)", 50, 250, DefaultValue = 75, Step = 5, Order = 701)]
    public int TankWelderT1Percent = 75;

    [Slider("  Tier 2 multiplier (%)", 50, 250, DefaultValue = 100, Step = 5, Order = 702)]
    public int TankWelderT2Percent = 100;

    [Slider("  Tier 3 multiplier (%)", 50, 250, DefaultValue = 125, Step = 5, Order = 703)]
    public int TankWelderT3Percent = 125;

    [Slider("  Tier 4 multiplier (%)", 50, 250, DefaultValue = 125, Step = 5, Order = 704)]
    public int TankWelderT4Percent = 125;

    [JsonIgnore] public float TankWelderT1Multiplier => TankWelderT1Percent / 100f;
    [JsonIgnore] public float TankWelderT2Multiplier => TankWelderT2Percent / 100f;
    [JsonIgnore] public float TankWelderT3Multiplier => TankWelderT3Percent / 100f;
    [JsonIgnore] public float TankWelderT4Multiplier => TankWelderT4Percent / 100f;

    // =====================================================================
    // Batteries rework
    // =====================================================================

    [Toggle("Enable battery rework", Tooltip = RequiresReloadTooltip, Order = 800)]
    public bool BatteryReworkEnabled = true;

    [Slider("  Reinforced Battery capacity", 100, 500, DefaultValue = 250, Step = 10, Order = 801)]
    public int ReinforcedBatteryCapacity = 250;

    [Slider("  Reinforced Power Cell capacity", 200, 1000, DefaultValue = 500, Step = 20, Order = 802)]
    public int ReinforcedPowerCellCapacity = 500;

    [Slider("  Hyper Battery capacity", 1000, 3000, DefaultValue = 1000, Step = 50, Order = 803)]
    public int HyperBatteryCapacity = 1000;

    [Slider("  Hyper Power Cell capacity", 2000, 6000, DefaultValue = 2000, Step = 100, Order = 804)]
    public int HyperPowerCellCapacity = 2000;

    // =====================================================================
    // Teleport Beacon
    // =====================================================================

    [Toggle("Enable Teleport Beacon", Tooltip = RequiresReloadTooltip, Order = 900)]
    public bool TeleportBeaconEnabled = false;

    [Slider("  Source base cost (J)", 0, 5000, DefaultValue = 250, Step = 25, Order = 901)]
    public int TeleportSourceCostJoules = 250;

    [Slider("  Target base cost (J)", 0, 5000, DefaultValue = 250, Step = 25, Order = 902)]
    public int TeleportTargetCostJoules = 250;

    [Slider("  Min power on both bases (%)", 0, 100, DefaultValue = 30, Step = 5, Order = 903)]
    public int TeleportMinBasePowerPercent = 30;

    [Slider("  Cooldown (s)", 0, 300, DefaultValue = 20, Step = 5, Order = 904)]
    public int TeleportCooldownSeconds = 20;

    [Slider("  Energy cost per 100m (J)", 0, 500, DefaultValue = 40, Step = 5, Order = 905)]
    public int TeleportCostPerHundredMeters = 40;

    [Slider("  Efficiency chip MK1 cost (%)", 10, 100, DefaultValue = 75, Step = 5, Order = 906)]
    public int TeleportEfficiencyMK1Percent = 75;

    [Slider("  Efficiency chip MK2 cost (%)", 10, 100, DefaultValue = 50, Step = 5, Order = 907)]
    public int TeleportEfficiencyMK2Percent = 50;

    [Slider("  Efficiency chip MK3 cost (%)", 5, 100, DefaultValue = 25, Step = 5, Order = 908)]
    public int TeleportEfficiencyMK3Percent = 25;

    // Creative/Freedom mode = teleport is automatically free because vanilla does
    // not require power. Survival/Hardcore normally pay, but the toggle makes it free.
    [Toggle("  Always free (no energy cost)", Order = 909)]
    public bool TeleportAlwaysFree = false;

    public float GetEfficiencyMultiplier(int tier) => tier switch
    {
        1 => TeleportEfficiencyMK1Percent / 100f,
        2 => TeleportEfficiencyMK2Percent / 100f,
        3 => TeleportEfficiencyMK3Percent / 100f,
        _ => 1f,
    };

    // =====================================================================
    // Locker Mover (moving full lockers)
    // =====================================================================

    [Toggle("Enable Locker Mover", Tooltip = RequiresReloadTooltip, Order = 1000)]
    public bool LockerMoverEnabled = true;

    // KeyCode name, see UnityEngine.KeyCode. "G" is the default. Later we can
    // make a proper dropdown; for now string configuration is sufficient.
    [Choice("  Keybind",
        new[] { "G", "H", "J", "K", "U", "P", "X", "B", "V", "N", "M" },
        Order = 1001)]
    public string LockerMoverKey = "G";

    [Toggle("  Require empty hands", Order = 1002)]
    public bool LockerMoverRequireEmptyHands = true;

    // =====================================================================
    // Inventory Viewer (aggregate overview across containers)
    // =====================================================================

    [Toggle("Enable Inventory Viewer", Tooltip = RequiresReloadTooltip, Order = 1300)]
    public bool InventoryViewerEnabled = false;

    [Choice("  Toggle key",
        new[] { "I", "J", "K", "L", "M", "N", "O", "P", "U", "Y" },
        Order = 1301)]
    public string InventoryViewerKey = "I";

    [Slider("  Scan range (m)", 0, 500, DefaultValue = 100, Step = 10, Order = 1302)]
    public int InventoryViewerRangeMeters = 100;

    [Toggle("  Include player inventory", Order = 1303)]
    public bool InventoryViewerIncludePlayer = true;

    // =====================================================================
    // AutoCraft (EasyCraft integration)
    // =====================================================================

    [Toggle("Enable AutoCraft", Order = 1100)]
    public bool AutoCraftEnabled = true;

    // Range first = default selection in the Nautilus Choice dropdown.
    [Choice("  Use nearby storage", new[] { "Range", "Inside base/pod", "Off" }, Order = 1101)]
    public string AutoCraftUseStorage = "Range";

    [Slider("  Range (m)", 50, 500, DefaultValue = 100, Step = 10, Order = 1102)]
    public int AutoCraftRangeMeters = 100;

    [Choice("  Return surplus to", new[] { "Inventory", "Lockers" }, Order = 1103)]
    public string AutoCraftReturnSurplus = "Inventory";

    [Toggle("  Better ingredient tooltips", Order = 1104)]
    public bool AutoCraftBetterTooltips = true;

    [Slider("  Shift multiplier (batch)", 1, 20, DefaultValue = 5, Step = 1, Order = 1105)]
    public int AutoCraftShiftMultiplier = 5;

    [Slider("  Ctrl multiplier (batch)", 1, 50, DefaultValue = 10, Step = 1, Order = 1106)]
    public int AutoCraftCtrlMultiplier = 10;

    // 100 = vanilla speed + consumption. 200 = 2x faster + 2x consumption. Scales
    // duration (1/mult) and energy cost (mult).
    [Slider("  Craft speed (%)", 50, 500, DefaultValue = 100, Step = 10, Order = 1107)]
    public int AutoCraftSpeedPercent = 100;

    // =====================================================================
    // Oxygen Auto-Refill
    // =====================================================================

    [Toggle("Enable faster oxygen refill", Order = 1200)]
    public bool OxygenRefillEnabled = true;

    // Vanilla = 30 units/sec when surfaced or in a base. Higher = faster tank refill.
    [Slider("  Refill rate (units/sec)", 30, 300, DefaultValue = 60, Step = 10, Order = 1201)]
    public int OxygenRefillRate = 60;

    [Toggle("  Refill all tanks in inventory", Order = 1202)]
    public bool OxygenRefillInventoryTanks = false;

    // =====================================================================
    // Scanner Room
    // =====================================================================

    [Toggle(ScannerRoomFeatureLabel, Tooltip = RequiresReloadTooltip, Order = 1400)]
    public bool ScannerRoomDrillableScanEnabled = true;

    [Toggle("Enable Dynamic Scanner Blips", Tooltip = "Requires reload. Configure blip size, distance and opacity in Options > Graphics.", Order = 1401)]
    public bool DynamicScannerBlipsEnabled = true;

    // =====================================================================
    // Easy Seeds
    // =====================================================================

    [Toggle("Enable Easy Seeds", Order = 1425)]
    public bool EasySeedsEnabled = true;

    [Toggle("  Require empty hands", Order = 1426)]
    public bool EasySeedsRequireEmptyHands = true;

    [Choice("  Harvest modifier",
        new[] { "Shift", "None", "Ctrl", "Alt", "LeftShift", "RightShift", "LeftCtrl", "RightCtrl", "LeftAlt", "RightAlt" },
        Order = 1427)]
    public string EasySeedsHarvestModifier = "Shift";

#if BELOWZERO
    [Keybind("  Harvest key", Order = 1428)]
    public KeyCode EasySeedsHarvestKey = KeyCode.Mouse0;
#endif

    // =====================================================================
    // Mobile Resource Scanner
    // =====================================================================

    [Toggle("Enable Mobile Resource Scanner", Tooltip = RequiresReloadTooltip, Order = 1450)]
    public bool MobileResourceScannerEnabled = true;

    [Toggle("  Require PDA scan entries", Order = 1451)]
    public bool MobileResourceScannerRequireScanned = false;

    [Toggle("  Show every TechType", Order = 1452)]
    public bool MobileResourceScannerShowAllTechTypes = false;

    [Slider("  Range (m)", 10, 600, DefaultValue = 250, Step = 5, Order = 1453)]
    public int MobileResourceScannerRangeMeters = 250;

    [Slider("  Scan interval (s)", 1, 60, DefaultValue = 10, Step = 1, Order = 1454)]
    public int MobileResourceScannerIntervalSeconds = 10;

    [Slider("  Scanner energy use (%)", 0, 200, DefaultValue = 100, Step = 5, Order = 1455)]
    public int MobileResourceScannerEnergyUsePercent = 100;

    [Slider("  Module range (m)", 10, 1000, DefaultValue = 500, Step = 10, Order = 1456)]
    public int MobileResourceScannerModuleRangeMeters = 500;

    [Slider("  Module scan interval (s)", 1, 60, DefaultValue = 10, Step = 1, Order = 1457)]
    public int MobileResourceScannerModuleIntervalSeconds = 10;

    [Slider("  Module energy use (%)", 0, 200, DefaultValue = 100, Step = 5, Order = 1458)]
    public int MobileResourceScannerModuleEnergyUsePercent = 100;

    [Toggle("  Module scan audio pulse", Order = 1459)]
    public bool MobileResourceScannerModuleAudioPulse = true;

    [Slider("  Max tracked targets", 10, 500, DefaultValue = 100, Step = 10, Order = 1460)]
    public int MobileResourceScannerMaxTargets = 100;

    [Slider("  Module HUD pip X", -800, 0, DefaultValue = -128, Step = 1, Order = 1461)]
    public int MobileResourceScannerModuleHudPipX = -128;

    [Slider("  Module HUD pip Y", 0, 700, DefaultValue = 376, Step = 1, Order = 1462)]
    public int MobileResourceScannerModuleHudPipY = 376;

    [Slider("  Keep highlights after unequip (s)", 0, 300, DefaultValue = 90, Step = 5, Order = 1463)]
    public int MobileResourceScannerHighlightLingerSeconds = 90;

    [Choice("  Open menu modifier",
        new[] { "None", "Shift", "Ctrl", "Alt", "LeftShift", "RightShift", "LeftCtrl", "RightCtrl", "LeftAlt", "RightAlt" },
        Order = 1464)]
    public string MobileResourceScannerMenuModifier = "None";

#if BELOWZERO
    [Keybind("  Open menu key", Order = 1465)]
    public KeyCode MobileResourceScannerMenuKey = KeyCode.Q;
#endif

    [Button("  Reset selected resource", Order = 1466)]
    public void ResetMobileResourceScannerResource(ButtonClickedEventArgs e)
    {
        MobileResourceScannerCurrentResource = TechType.None.ToString();
        MobileResourceScannerModuleCurrentResource = TechType.None.ToString();
        Save();
        InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.SetCurrentResource(TechType.None);
        InferiusQoL.Features.MobileResourceScanner.MobileResourceScannerFeature.SetModuleCurrentResource(TechType.None);
    }

    public string MobileResourceScannerCurrentResource = "None";
    public string MobileResourceScannerModuleCurrentResource = "None";

    // =====================================================================
    // Singleton
    // =====================================================================

    public static InferiusConfig Instance { get; } = OptionsPanelHandler.RegisterModOptions<InferiusConfig>();

    // Nautilus attribute-based ConfigFile does not call On<Field>Changed handlers,
    // which belong to the imperative API convention. Runtime reactions to Options
    // menu changes are handled by the ConfigSavePatch Harmony patch, which hooks
    // ConfigFile.Save and then calls feature ApplyRuntime methods.
}
