# Exercise the production planner and tooltip writer with game substitutes.
# Run in a fresh pwsh process; no running game required.
$ErrorActionPreference = 'Stop'
$source = Get-Content (Join-Path $PSScriptRoot '../InferiusQoL/Features/AutoCraft/AutoCraftMain.cs') -Raw
$plannerStart = $source.IndexOf('    public static bool IsCraftRecipeFulfilledAdvanced(')
$plannerEnd = $source.IndexOf('    /// <summary>', $plannerStart)
$tooltipStart = $source.IndexOf('    public static void WriteIngredients(')
$tooltipEnd = $source.IndexOf("`ninternal static class DictSumExt", $tooltipStart)
if ($plannerStart -lt 0 -or $plannerEnd -lt 0 -or $tooltipStart -lt 0 -or $tooltipEnd -lt 0) {
    throw 'Could not locate production planner/tooltip methods'
}
$production = 'public static class AutoCraftMain {' + $source.Substring($plannerStart, $plannerEnd - $plannerStart) + $source.Substring($tooltipStart, $tooltipEnd - $tooltipStart)
$stubs = @'
using System;
using System.Collections.Generic;
using System.Text;
public enum TechType { None, OverrideModule, ParallelProcessingUnit, Headlamp, IonBattery, CopperWire, Raw }
public enum EquipmentType { None, Hand, Head, Chip, Tank, Body, Gloves, BatteryCharger }
public class Ingredient {
    public TechType techType; public int amount;
    public Ingredient(TechType type, int count = 1) { techType = type; amount = count; }
}
public static class Inventory { public static object main = new object(); }
public static class GameModeCompatibility {
    public static bool Ingredients = true;
    public static bool RequiresIngredients() => Ingredients;
}
public static class CrafterLogic {
    public static HashSet<TechType> Locked = new HashSet<TechType>();
    public static bool IsCraftRecipeUnlocked(TechType type) => !Locked.Contains(type);
}
public static class TechData {
    public static Dictionary<TechType, IList<Ingredient>> Recipes = new Dictionary<TechType, IList<Ingredient>> {
        [TechType.OverrideModule] = new[] { new Ingredient(TechType.ParallelProcessingUnit), new Ingredient(TechType.CopperWire) },
        [TechType.ParallelProcessingUnit] = new[] { new Ingredient(TechType.CopperWire) },
        [TechType.Headlamp] = new[] { new Ingredient(TechType.IonBattery) },
        [TechType.IonBattery] = new[] { new Ingredient(TechType.Raw) },
        [TechType.CopperWire] = new[] { new Ingredient(TechType.Raw, 2) }
    };
    public static IList<Ingredient> GetIngredients(TechType type) => Recipes.TryGetValue(type, out var recipe) ? recipe : null;
    public static EquipmentType GetEquipmentType(TechType type) => type == TechType.IonBattery ? EquipmentType.BatteryCharger : EquipmentType.None;
    public static int GetCraftAmount(TechType type) => 1;
    public static IList<TechType> GetLinkedItems(TechType type) => null;
}
public static class AutoCraftSettings {
    public static bool AutoCraft = true;
    public static HashSet<TechType> DisabledAutoCraftRecipes = new HashSet<TechType>();
}
public static class ClosestItemContainers {
    public static Dictionary<TechType, int> Items = new Dictionary<TechType, int>();
    public static int GetPickupCount(TechType type) => Items.TryGetValue(type, out int count) ? count : 0;
}
public static class ClosestFabricators {
    public static bool Available = true;
    public static bool CanCraft(TechType type) => Available;
}
public static class Mathf { public static int Max(int a, int b) => Math.Max(a, b); }
public static class SpriteManager { public static object Get(TechType type) => null; }
public class Language { public static Language main = new Language(); }
public class IngredientStrings { public string Get(TechType type) => type.ToString(); }
public static class TooltipFactory { public static IngredientStrings techTypeIngredientStrings = new IngredientStrings(); }
public static class TechTypeExtensions {
    public static string GetOrFallback(Language language, string name, TechType type) => name;
}
public class TooltipIcon {
    public string Text;
    public TooltipIcon(object sprite, string text) { Text = text; }
}
public static class DictionaryExtensions {
    public static void Inc(this Dictionary<TechType, int> dict, TechType type, int count = 1) {
        dict.TryGetValue(type, out int old); dict[type] = old + count;
    }
}
public static class AutoCraftBlueprintTests {
    static int checks;
    static void Check(bool pass, string message) { checks++; if (!pass) throw new Exception(message); }
    static void Tooltip(TechType type, bool green, int amount = 1) {
        var icons = new List<TooltipIcon>();
        AutoCraftMain.WriteIngredients(new[] { new Ingredient(type, amount) }, icons);
        Check(icons.Count == 1 && icons[0].Text.Contains(green ? "#94DE00FF" : "#DF4026FF"), "Tooltip for " + type);
    }
    static void Reset() {
        CrafterLogic.Locked.Clear(); ClosestItemContainers.Items.Clear();
        ClosestItemContainers.Items[TechType.Raw] = 20;
        ClosestFabricators.Available = true; GameModeCompatibility.Ingredients = true;
        AutoCraftSettings.AutoCraft = true;
    }
    public static string Run() {
        Reset();
        CrafterLogic.Locked.Add(TechType.ParallelProcessingUnit);
        Check(!AutoCraftMain.IsCraftRecipeFulfilledAdvanced(TechType.OverrideModule), "Unknown PPU must block override module");
        Tooltip(TechType.ParallelProcessingUnit, false);
        Tooltip(TechType.CopperWire, true);
        ClosestItemContainers.Items[TechType.ParallelProcessingUnit] = 1;
        Check(AutoCraftMain.IsCraftRecipeFulfilledAdvanced(TechType.OverrideModule), "Owned locked ingredient may be used");
        Tooltip(TechType.ParallelProcessingUnit, true);
        Tooltip(TechType.ParallelProcessingUnit, false, 2);
        ClosestItemContainers.Items.Remove(TechType.ParallelProcessingUnit);
        CrafterLogic.Locked.Clear();
        Check(AutoCraftMain.IsCraftRecipeFulfilledAdvanced(TechType.OverrideModule), "Unlock must take effect immediately");
        Tooltip(TechType.ParallelProcessingUnit, true);
        CrafterLogic.Locked.Add(TechType.CopperWire);
        Check(!AutoCraftMain.IsCraftRecipeFulfilledAdvanced(TechType.OverrideModule), "Nested locked recipe must block crafting");
        Tooltip(TechType.ParallelProcessingUnit, false);
        Reset();
        CrafterLogic.Locked.Add(TechType.IonBattery);
        Check(!AutoCraftMain.IsCraftRecipeFulfilledAdvanced(TechType.Headlamp), "Unknown ion battery must block headlamp");
        Tooltip(TechType.IonBattery, false);
        ClosestItemContainers.Items[TechType.IonBattery] = 1;
        Check(AutoCraftMain.IsCraftRecipeFulfilledAdvanced(TechType.Headlamp), "Owned ion battery may be used");
        ClosestItemContainers.Items.Remove(TechType.IonBattery);
        CrafterLogic.Locked.Clear();
        Check(AutoCraftMain.IsCraftRecipeFulfilledAdvanced(TechType.Headlamp), "Known ion battery must remain auto-craftable");
        AutoCraftSettings.AutoCraft = false;
        Check(!AutoCraftMain.IsCraftRecipeFulfilledAdvanced(TechType.Headlamp), "Respect disabled auto-craft");
        Reset(); ClosestFabricators.Available = false;
        Check(!AutoCraftMain.IsCraftRecipeFulfilledAdvanced(TechType.Headlamp), "Respect missing fabricator");
        Reset(); ClosestItemContainers.Items[TechType.Raw] = 1;
        Check(!AutoCraftMain.IsCraftRecipeFulfilledAdvanced(TechType.OverrideModule), "Respect insufficient materials");
        Reset(); CrafterLogic.Locked.Add(TechType.IonBattery);
        GameModeCompatibility.Ingredients = false;
        Check(AutoCraftMain.IsCraftRecipeFulfilledAdvanced(TechType.Headlamp), "Preserve ingredient-free mode");
        Tooltip(TechType.IonBattery, true);
        Check(ClosestItemContainers.Items[TechType.Raw] == 20, "Planning must not consume inventory");
        return checks + " auto-craft blueprint checks passed";
    }
}
'@
Add-Type -TypeDefinition ($stubs + $production)
[AutoCraftBlueprintTests]::Run()
