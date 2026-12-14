#if BELOWZERO
namespace InferiusQoL.Features.SeatruckCharging;

using System.Collections.Generic;
using BepInEx.Bootstrap;
using InferiusQoL.Assets;
using InferiusQoL.Logging;
using Nautilus.Assets;
using Nautilus.Assets.Gadgets;
using Nautilus.Assets.PrefabTemplates;
using Nautilus.Crafting;
using UnityEngine;

internal static class SeatruckChargingModules
{
    internal const string SolarPluginId = "com.snmodding.nautilus.SeatruckSolar";
    internal const string ThermalPluginId = "com.snmodding.nautilus.SeatruckThermal";

    // Retain the original prefab IDs so existing crafted/equipped modules survive migration.
    internal const string SolarClassId = "SeatruckSolar";
    internal const string ThermalClassId = "SeatruckThermal";
    internal static TechType SolarTechType { get; private set; } = TechType.None;
    internal static TechType ThermalTechType { get; private set; } = TechType.None;
    internal static bool ExternalSolar => Chainloader.PluginInfos.ContainsKey(SolarPluginId);
    internal static bool ExternalThermal => Chainloader.PluginInfos.ContainsKey(ThermalPluginId);

    internal static void Register()
    {
        // Register even when charging is disabled: saved modules must remain valid items.
        // An installed standalone plugin owns its own prefab and charging patches.
        if (!ExternalSolar)
            SolarTechType = RegisterModule(SolarClassId, "Seatruck Solar Charger Module",
                "Converts sunlight into electrical power for the Seatruck. Efficiency decreases with depth. Does not stack.",
                IconLoader.LoadOrFallback("seamothsolarcharge.png", TechType.SolarPanel), new List<Ingredient>
                {
                    new Ingredient(TechType.AdvancedWiringKit, 1),
                    new Ingredient(TechType.EnameledGlass, 1)
                });
        else
            QoLLog.Warning(Category.Seatruck, "Standalone Seatruck Solar detected; its module and charging remain externally controlled.");

        if (!ExternalThermal)
            ThermalTechType = RegisterModule(ThermalClassId, "Seatruck Thermal Reactor Module",
                "Recharges Seatruck power cells using environmental heat. Does not stack.",
                SpriteManager.Get(TechType.ExosuitThermalReactorModule), new List<Ingredient>
                {
                    new Ingredient(TechType.Kyanite, 2),
                    new Ingredient(TechType.Polyaniline, 2),
                    new Ingredient(TechType.WiringKit, 1)
                });
        else
            QoLLog.Warning(Category.Seatruck, "Standalone Seatruck Thermal detected; its module and charging remain externally controlled.");

        CreativeModeUnlocks.UnlockOnStart(Category.Seatruck, "Seatruck charging modules", SolarTechType, ThermalTechType);
    }

    private static TechType RegisterModule(string classId, string name, string description,
        Sprite icon, List<Ingredient> ingredients)
    {
        var info = PrefabInfo.WithTechType(classId, name, description)
            .WithIcon(icon)
            .WithSizeInInventory(new Vector2int(1, 1));
        var prefab = new CustomPrefab(info);
        prefab.SetGameObject(new CloneTemplate(info, TechType.ExosuitThermalReactorModule));
        prefab.SetPdaGroupCategory(TechGroup.VehicleUpgrades, TechCategory.VehicleUpgrades);
        prefab.SetUnlock(TechType.SeaTruck);
        prefab.SetEquipment(EquipmentType.SeaTruckModule).WithQuickSlotType(QuickSlotType.Passive);
        prefab.SetRecipe(new RecipeData { craftAmount = 1, Ingredients = ingredients })
            .WithFabricatorType(CraftTree.Type.Fabricator)
            .WithStepsToFabricatorTab("Upgrades", "SeatruckUpgrades")
            .WithCraftingTime(5f);
        prefab.Register();
        QoLLog.Info(Category.Seatruck, $"Registered {name} as {info.TechType}");
        return info.TechType;
    }
}
#endif
