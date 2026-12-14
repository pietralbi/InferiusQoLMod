# Exercise the production registration with captured Nautilus calls.
param([switch]$Subnautica)
$ErrorActionPreference = 'Stop'
$source = Get-Content (Join-Path $PSScriptRoot '../InferiusQoL/Features/StasisRifle/StasisRifleFeature.cs') -Raw
$source = $source.Replace('namespace InferiusQoL.Features.StasisRifle;', 'namespace InferiusQoL.Features.StasisRifle {')
$source = $source.Replace('#pragma warning restore CS0612', "}`n#pragma warning restore CS0612")
$stubs = @'
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
public enum TechType { None, StasisRifle, Workbench, RadioTowerPPU, ComputerChip, Battery, Magnetite, Titanium }
public enum EquipmentType { Hand }
public enum QuickSlotType { Selectable }
public enum TechGroup { Personal }
public enum TechCategory { Tools }
public static class CraftTree { public enum Type { Fabricator } }
public class Ingredient {
    public TechType techType; public int amount;
    public Ingredient(TechType type, int count) { techType = type; amount = count; }
}
namespace InferiusQoL.Config {
    public static class InferiusConfig {
        public static Settings Instance = new Settings();
        public class Settings { public bool StasisRifleEnabled = true; }
    }
}
namespace InferiusQoL.Logging {
    public enum Category { Core }
    public static class QoLLog { public static void Info(Category category, string message) {} }
}
namespace Nautilus.Crafting {
    public class RecipeData { public int craftAmount; public List<Ingredient> Ingredients; }
}
namespace Nautilus.Handlers {
    public static class Captured {
        public static int Calls, Nodes;
        public static Dictionary<string, object> Values = new Dictionary<string, object>();
        public static void Set(string key, TechType tech, object value) {
            if (tech != TechType.StasisRifle) throw new Exception("Changed another item: " + tech);
            Calls++; Values[key] = value;
        }
    }
    public static class CraftDataHandler {
        public static void SetRecipeData(TechType tech, Nautilus.Crafting.RecipeData recipe) => Captured.Set("Recipe", tech, recipe);
        public static void SetItemSize(TechType tech, int x, int y) => Captured.Set("Size", tech, new[] { x, y });
        public static void SetEquipmentType(TechType tech, EquipmentType type) => Captured.Set("Equipment", tech, type);
        public static void SetQuickSlotType(TechType tech, QuickSlotType type) => Captured.Set("QuickSlot", tech, type);
        public static void SetCraftingTime(TechType tech, float time) => Captured.Set("Time", tech, time);
        public static void AddToGroup(TechGroup group, TechCategory category, TechType tech) => Captured.Set("Group", tech, group + "/" + category);
    }
    public static class CraftTreeHandler {
        public static void AddCraftingNode(CraftTree.Type tree, TechType tech, params string[] path) {
            Captured.Nodes++; Captured.Set("Path", tech, tree + "/" + string.Join("/", path));
        }
    }
    public static class KnownTechHandler {
        public static void SetCompoundUnlock(TechType tech, List<TechType> dependencies) => Captured.Set("Dependencies", tech, dependencies);
    }
}
public static class StasisRifleTests {
    static int assertions;
    static void Check(bool pass, string message) { assertions++; if (!pass) throw new Exception(message); }
    public static string Run() {
#if BELOWZERO
        var type = typeof(InferiusQoL.Features.StasisRifle.StasisRifleFeature);
        var register = type.GetMethod("Register", BindingFlags.Static | BindingFlags.NonPublic);
        var registered = type.GetProperty("Registered", BindingFlags.Static | BindingFlags.NonPublic);
        InferiusQoL.Config.InferiusConfig.Instance.StasisRifleEnabled = false;
        register.Invoke(null, null);
        Check(Nautilus.Handlers.Captured.Calls == 0 && !(bool)registered.GetValue(null), "Disabled feature must not modify native data");
        InferiusQoL.Config.InferiusConfig.Instance.StasisRifleEnabled = true;
        register.Invoke(null, null);
        var values = Nautilus.Handlers.Captured.Values;
        Check((bool)registered.GetValue(null), "Registration status");
        var recipe = (Nautilus.Crafting.RecipeData)values["Recipe"];
        Check(recipe.craftAmount == 1 && recipe.Ingredients.Count == 4, "One rifle, four ingredients");
        var amounts = recipe.Ingredients.ToDictionary(i => i.techType, i => i.amount);
        Check(amounts[TechType.ComputerChip] == 1 && amounts[TechType.Battery] == 1
            && amounts[TechType.Magnetite] == 2 && amounts[TechType.Titanium] == 1, "Original SN recipe");
        Check(((int[])values["Size"]).SequenceEqual(new[] { 2, 2 }), "Native inventory dimensions");
        Check((EquipmentType)values["Equipment"] == EquipmentType.Hand && (QuickSlotType)values["QuickSlot"] == QuickSlotType.Selectable, "Selectable handheld tool");
        Check((float)values["Time"] == 5f, "Native crafting time");
        Check((string)values["Group"] == "Personal/Tools" && (string)values["Path"] == "Fabricator/Personal/Tools", "Fabricator and PDA location");
        Check(((List<TechType>)values["Dependencies"]).SequenceEqual(new[] { TechType.Workbench, TechType.RadioTowerPPU }), "Both Modification Station and Parallel Processing Unit blueprint dependencies");
        // Compound dependency registration is used by native KnownTech.AddRange
        // during save loading, and appears in its Creative GetAllUnlockables.
        int calls = Nautilus.Handlers.Captured.Calls;
        register.Invoke(null, null);
        Check(Nautilus.Handlers.Captured.Calls == calls && Nautilus.Handlers.Captured.Nodes == 1, "Repeated registration cannot duplicate nodes");
#else
        Check(typeof(StasisRifleTests).Assembly.GetType("InferiusQoL.Features.StasisRifle.StasisRifleFeature") == null,
            "Original Subnautica must exclude the restoration feature");
#endif
        return assertions + " stasis rifle checks passed";
    }
}
'@
$target = if ($Subnautica) { 'SUBNAUTICA' } else { 'BELOWZERO' }
Add-Type -TypeDefinition ($stubs + "`n" + $source) -CompilerOptions @("/define:$target")
[StasisRifleTests]::Run()
