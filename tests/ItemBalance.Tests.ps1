param([switch]$BelowZero)
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '../InferiusQoL'

# Execute production recipe registration with a recording prefab boundary. This
# checks each target's dependency graph and oxygen math without loading Unity.
function Get-Method([string]$source, [string]$signature) {
    $start = $source.IndexOf($signature, [StringComparison]::Ordinal)
    if ($start -lt 0) { throw "Missing production method: $signature" }
    $brace = $source.IndexOf('{', $start)
    $depth = 1; $end = $brace + 1
    while ($depth -gt 0 -and $end -lt $source.Length) {
        if ($source[$end] -eq '{') { $depth++ }
        elseif ($source[$end] -eq '}') { $depth-- }
        $end++
    }
    if ($depth) { throw "Unbalanced method: $signature" }
    return $source.Substring($start, $end - $start)
}
$config = Get-Content (Join-Path $root 'Config/InferiusConfig.cs') -Raw
$sources = @{}
foreach ($entry in @{
    TankWelderItems = 'TankWelder/TankWelderItems.cs'
    BackpackItems = 'Backpacks/BackpackItems.cs'
    BatteryItems = 'Batteries/BatteryItems.cs'
    TeleportEfficiencyChips = 'TeleportBeacon/TeleportEfficiencyChips.cs'
    JumpJet = 'ExosuitSpeed/ExosuitJumpJetModule.cs'
}.GetEnumerator()) { $sources[$entry.Key] = Get-Content (Join-Path $root ('Features/' + $entry.Value)) -Raw }
$names = @('None', 'PlasteelTank') + @([regex]::Matches(($sources.Values -join "`n"), 'TechType\.(\w+)') | ForEach-Object { $_.Groups[1].Value } | Where-Object { $_ -notin @('None', 'PlasteelTank', 'ToString') } | Sort-Object -Unique)
$header = 'public enum TechType { ' + ($names -join ',') + ' }'
$stubs = @'
using System;
using System.Collections.Generic;
using System.Linq;
using InferiusQoL.Config;
using InferiusQoL.Logging;
using UnityEngine;
public enum Category { TankWelder, Backpack, Battery, Teleport }
public static class Plugin { public static bool HasRadialMenu; }
public static class CraftTree { public enum Type { Fabricator, Workbench } }
public class Ingredient {
    public TechType techType; public int amount;
    public Ingredient(TechType type, int count) { techType = type; amount = count; }
}
public class RecipeData { public int craftAmount; public List<Ingredient> Ingredients; }
public sealed class Entry {
    public TechType Type, Unlock; public RecipeData Recipe; public float Capacity;
}
public static class Recipes {
    public static readonly Dictionary<string, Entry> All = new Dictionary<string, Entry>();
    public static TechType Add(string id, TechType unlock, RecipeData recipe, float capacity = 0) {
        var type = (TechType)(1000 + All.Count);
        All.Add(id, new Entry { Type = type, Unlock = unlock, Recipe = recipe, Capacity = capacity });
        return type;
    }
}
public static class TeleportBeaconItem { public static TechType TechType = (TechType)2000; }
namespace UnityEngine {
    public class GameObject {
        public Oxygen Oxygen = new Oxygen();
        public T GetComponent<T>() where T : class { return Oxygen as T; }
    }
}
public class Oxygen { public float oxygenCapacity, oxygenAvailable; public bool isPlayer; }
public static class Mathf { public static float Min(float a, float b) => Math.Min(a, b); }
namespace InferiusQoL {
    public static class CreativeModeUnlocks { public static void UnlockOnStart(Category c, string text, params TechType[] types) {} }
}
namespace InferiusQoL.Logging {
    public static class QoLLog { public static void Info(Category c, string text) {} public static void Error(Category c, string text) { throw new Exception(text); } }
}
namespace InferiusQoL.Config {
    public class SliderAttribute : Attribute {
        public float DefaultValue, Step; public int Order;
        public SliderAttribute(string name, float min, float max) {}
    }
'@
$configFields = @()
foreach ($name in @('InventoryExtraCols', 'InventoryStackingMaxStackSize', 'TankWelderT1Percent', 'TankWelderT2Percent', 'TankWelderT3Percent', 'TankWelderT4Percent', 'HyperBatteryCapacity', 'HyperPowerCellCapacity', 'OxygenRefillRate', 'ExosuitJumpJetHoverPercent', 'ExosuitJumpJetThrustDrainPercent')) {
    $match = [regex]::Match($config, '(?m)^    \[Slider\([^\r\n]+\)\]\s+public int ' + $name + ' = [^;]+;')
    if (!$match.Success) { throw "Missing slider/default: $name" }
    $configFields += $match.Value
}
$jetDefaults = [regex]::Match($config, '(?s)#if BELOWZERO\s+private const int DefaultJumpJetHoverPercent.*?#endif').Value
$multipliers = [regex]::Matches($config, 'public float TankWelderT[1-4]Multiplier => [^;]+;') | ForEach-Object { $_.Value }
$booleans = [regex]::Matches($config, 'public bool (?:OxygenRefillInventoryTanks|TankWelderEnabled) = [^;]+;') | ForEach-Object { $_.Value }
$production = 'public class InferiusConfig {' + "`n" + $jetDefaults + "`n" + ($configFields -join "`n") + ($multipliers -join "`n") + ($booleans -join "`n") + 'public static InferiusConfig Instance = new InferiusConfig(); } }'
$production += [regex]::Match($sources.TankWelderItems, '(?s)public enum MergedTankTier\s*\{.*?\}').Value
$capacitySource = Get-Content (Join-Path $root 'Features/TankWelder/MergedTankCapacity.cs') -Raw
$production += 'public static class MergedTankCapacity {' + [regex]::Match($capacitySource, 'private const float CombinedDonorOxygen = [^;]+;').Value
$production += Get-Method $capacitySource 'internal static float GetCapacity('
$production += Get-Method $capacitySource 'internal static void Apply(Oxygen oxygen, MergedTankTier tier,'
$production += '}'
foreach ($name in @('TankWelderItems', 'BackpackItems', 'BatteryItems', 'TeleportEfficiencyChips')) {
    $source = $sources[$name]
    $fields = [regex]::Matches($source, 'public static TechType \w+ \{ get; private set; \} = TechType.None;|private const (?:string|float) \w+ = [^;]+;|private const TechType \w+ = [^;]+;') | ForEach-Object { $_.Value }
    # Include both game-specific icon constants; the original directives select one.
    if ($name -eq 'BackpackItems') {
        $fields = $fields | Where-Object { $_ -notmatch 'TemplateTechType|SmallIconFallback' }
        $fields += [regex]::Match($source, '(?s)#if BELOWZERO.*?#endif').Value
    }
    $production += "`npublic static class $name {`n" + ($fields -join "`n") + "`n" + (Get-Method $source 'public static void Register()')
    switch ($name) {
        TankWelderItems {
            $production += Get-Method $source 'private static void ConfigureMergedTankPrefab('
            $production += @'
private static TechType RegisterMergedTank(string classId, string displayName, string description, TechType unlockAfter, MergedTankTier tier, bool lightweight, RecipeData recipe) {
    var obj = new GameObject(); ConfigureMergedTankPrefab(obj, classId, tier, lightweight);
    return Recipes.Add(classId, unlockAfter, recipe, obj.Oxygen.oxygenCapacity);
}
'@
        }
        BackpackItems { $production += 'private static TechType RegisterTier(string classId, string displayName, string description, TechType iconReference, TechType unlockAfter, RecipeData recipe, CraftTree.Type fabricator, string[] tabPath) => Recipes.Add(classId, unlockAfter, recipe);' }
        BatteryItems { $production += 'private static void InjectIntoChargers() {} private static TechType RegisterBattery(string classId, string displayName, string description, TechType cloneFrom, TechType unlockAfter, bool isPowerCell, RecipeData recipe, bool isHyper) => Recipes.Add(classId, unlockAfter, recipe);' }
        TeleportEfficiencyChips { $production += 'private static TechType RegisterChip(string classId, string displayName, string description, TechType unlockAfter, RecipeData recipe) => Recipes.Add(classId, unlockAfter, recipe);' }
    }
    $production += '}'
}
# Compile the actual MK2 recipe expression with the target preprocessor symbol.
$jetRecipe = [regex]::Match($sources.JumpJet, '(?s)new RecipeData\s*\{.*?\n            \}').Value
if (!$jetRecipe) { throw 'Missing jump jet recipe' }
$production += 'public static class JumpJet { public static RecipeData Recipe() => ' + $jetRecipe + '; }'
$harness = @'
public static class BalanceTests {
    private static int count;
    private static void Check(bool ok, string message) { count++; if (!ok) throw new Exception(message); }
    private static bool Has(Entry e, TechType type, int amount) => e.Recipe.Ingredients.Any(i => i.techType == type && i.amount == amount);
    public static string Run() {
        TankWelderItems.Register(); BackpackItems.Register(); BatteryItems.Register(); TeleportEfficiencyChips.Register();
        var cfg = InferiusConfig.Instance;
        foreach (var field in typeof(InferiusConfig).GetFields()) {
            var slider = (SliderAttribute)Attribute.GetCustomAttribute(field, typeof(SliderAttribute));
            if (slider != null) Check(Convert.ToSingle(field.GetValue(cfg)) == slider.DefaultValue, "Option reset disagrees with initial value: " + field.Name);
        }
        Check(cfg.InventoryExtraCols == 0 && cfg.InventoryStackingMaxStackSize == 5, "Default inventory logistics");
        Check(cfg.OxygenRefillRate == 60 && !cfg.OxygenRefillInventoryTanks, "Spare oxygen is not refilled for free");
        Check(cfg.HyperBatteryCapacity == 1000 && cfg.HyperPowerCellCapacity == 2000, "Hyper capacity defaults");
        float[] capacities = { 270, 360, 450, 450 };
        for (int tier = 1; tier <= 4; tier++) {
            var tank = Recipes.All["InferiusMergedTankT" + tier];
            Check(tank.Capacity == capacities[tier - 1], "Tank oxygen tier " + tier);
            if (tier == 1) Check(tank.Unlock == TechType.HighCapacityTank && Has(tank, TechType.HighCapacityTank, 2), "Obtainable donor and unlock in both games");
            else {
                var previous = Recipes.All["InferiusMergedTankT" + (tier - 1)].Type;
                Check(tank.Unlock == previous && Has(tank, previous, 1), "Tank upgrade consumes and unlocks from previous tier");
            }
        }
        var third = Recipes.All["InferiusMergedTankT3"];
        Check(Has(third, TechType.Nickel, 2) && !Has(third, TechType.Kyanite, 1), "Intermediate tank precedes Kyanite");
        Check(Has(Recipes.All["InferiusMergedTankT4"], TechType.Kyanite, 1), "Lightweight capstone retains deep gate");
        var large = Recipes.All["InferiusBackpackLarge"];
        Check(Has(large, TechType.AramidFibers, 1) && !Has(large, TechType.Kyanite, 1), "Backpack uses advanced textiles before Kyanite");
        Check(Has(large, Recipes.All["InferiusBackpackMedium"].Type, 1), "Backpack upgrade consumes previous tier");
        Check(Has(Recipes.All["InferiusTeleportEfficiencyMK2"], TechType.Nickel, 2), "Efficiency MK2 avoids duplicate Kyanite tax");
        var jet = new Entry { Recipe = JumpJet.Recipe() };
        Check(Has(jet, TechType.ExosuitJetUpgradeModule, 1), "MK2 consumes native jump jets");
        var battery = Recipes.All["InferiusReinforcedBattery"];
        var cell = Recipes.All["InferiusReinforcedPowerCell"];
        var hyper = Recipes.All["InferiusHyperBattery"];
        var hyperCell = Recipes.All["InferiusHyperPowerCell"];
        Check(Has(hyper, TechType.PrecursorIonBattery, 1) && Has(hyperCell, TechType.PrecursorIonPowerCell, 1), "Hyper consumes ion predecessors");
        Check(Has(hyper, TechType.Kyanite, 1) && Has(hyperCell, TechType.Kyanite, 1), "Hyper retains endgame resource gate");
#if BELOWZERO
        foreach (var entry in Recipes.All.Values) Check(!entry.Recipe.Ingredients.Any(i => i.techType == TechType.PlasteelTank) && entry.Unlock != TechType.PlasteelTank, "BZ graph cannot depend on cut tank");
        Check(Has(battery, TechType.AluminumOxide, 1) && Has(cell, TechType.AluminumOxide, 2), "BZ cell has higher Ruby cost");
        Check(Has(battery, TechType.Diamond, 1) && Has(cell, TechType.Diamond, 1), "BZ reinforced Diamond replacement");
        Check(Has(hyper, TechType.Nickel, 1) && Has(hyperCell, TechType.Nickel, 1), "BZ Hyper Nickel replacement");
        Check(!new[] { battery, cell, hyper, hyperCell, Recipes.All["InferiusMergedTankT2"] }.Any(e => e.Recipe.Ingredients.Any(i => i.techType == TechType.Magnetite)), "BZ endurance recipes do not repeatedly tax Magnetite");
        Check(Has(Recipes.All["InferiusBackpackMedium"], TechType.WiringKit, 1), "BZ medium backpack electronics cost");
        Check(Has(jet, TechType.Nickel, 2) && !Has(jet, TechType.Kyanite, 1), "BZ jets before Crystal Caves");
        Check(cfg.ExosuitJumpJetHoverPercent == 130 && cfg.ExosuitJumpJetThrustDrainPercent == 150, "BZ standalone jet tuning");
#else
        Check(Has(battery, TechType.Magnetite, 1) && Has(cell, TechType.Magnetite, 1), "SN reinforced recipes preserved");
        Check(Has(hyper, TechType.Magnetite, 2) && Has(hyperCell, TechType.Magnetite, 2), "SN Hyper recipes preserved");
        Check(Has(jet, TechType.Kyanite, 1) && Has(jet, TechType.Sulphur, 2), "SN late jet gate preserved");
        Check(cfg.ExosuitJumpJetHoverPercent == 120 && cfg.ExosuitJumpJetThrustDrainPercent == 175, "SN combination jet tuning");
#endif
        // Existing custom percentages retain their meaning, rather than being rescaled.
        cfg.TankWelderT1Percent = 100;
        Recipes.All.Clear(); TankWelderItems.Register();
        Check(Recipes.All["InferiusMergedTankT1"].Capacity == 360, "Saved percentage semantics preserved");
        return "PASS: " + count + " item balance checks";
    }
}
'@
$target = if ($BelowZero) { 'BELOWZERO' } else { 'SUBNAUTICA' }
Add-Type -TypeDefinition ($stubs + "`n" + $header + "`n" + $production + "`n" + $harness) -CompilerOptions @("/define:$target", '/nullable:disable')
[BalanceTests]::Run()
