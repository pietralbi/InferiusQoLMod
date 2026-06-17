namespace InferiusQoL.Features.MobileResourceScanner;

using System.Collections.Generic;
using InferiusQoL.Assets;
using InferiusQoL.Logging;
using Nautilus.Assets;
using Nautilus.Assets.Gadgets;
using Nautilus.Assets.PrefabTemplates;
using Nautilus.Crafting;
using Nautilus.Handlers;
using UnityEngine;

internal static class MobileResourceScannerVehicleModule
{
    public const string ClassId = "InferiusMobileResourceScannerVehicleModule";

    public static TechType TechType { get; private set; } = TechType.None;

    public static void Register()
    {
        var info = PrefabInfo
            .WithTechType(
                ClassId,
                "Mobile Resource Scanner Module",
                "Install in a Seamoth or Prawn Suit module slot to track one selected resource around the vehicle.")
            .WithIcon(IconLoader.LoadOrFallback("MobileScannerModule.png", TechType.MapRoomHUDChip))
            .WithSizeInInventory(new Vector2int(1, 1));

        var prefab = new CustomPrefab(info);
        prefab.SetGameObject(new CloneTemplate(info, TechType.VehiclePowerUpgradeModule));
        prefab.SetPdaGroupCategory(TechGroup.VehicleUpgrades, TechCategory.VehicleUpgrades);
        prefab.SetUnlock(TechType.BaseMapRoom);
        prefab.SetEquipment(EquipmentType.VehicleModule)
            .WithQuickSlotType(QuickSlotType.Instant);

        prefab.SetRecipe(new RecipeData
            {
                craftAmount = 1,
                Ingredients = new List<Ingredient>
                {
                    new Ingredient(TechType.MapRoomHUDChip, 1),
                    new Ingredient(TechType.Magnetite, 1),
                    new Ingredient(TechType.AdvancedWiringKit, 1)
                }
            })
            .WithFabricatorType(CraftTree.Type.SeamothUpgrades)
            .WithStepsToFabricatorTab("CommonModules")
            .WithCraftingTime(5f);

        prefab.Register();
        TechType = info.TechType;
        InferiusQoL.CreativeModeUnlocks.UnlockOnStart(
            Category.MobileScanner,
            "Mobile Resource Scanner vehicle module",
            TechType);
        CraftDataHandler.SetEnergyCost(TechType, 0f);

        QoLLog.Info(Category.MobileScanner, $"Registered Mobile Resource Scanner vehicle module as {TechType}");
    }

    public static bool IsScannerModule(TechType techType)
    {
        return TechType != TechType.None && techType == TechType;
    }
}
