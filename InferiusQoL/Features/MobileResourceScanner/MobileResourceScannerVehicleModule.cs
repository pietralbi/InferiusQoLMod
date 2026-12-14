namespace InferiusQoL.Features.MobileResourceScanner;

using System.Collections.Generic;
#if BELOWZERO
using HarmonyLib;
#endif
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
#if BELOWZERO
    // A dedicated type keeps compatibility local to this module, including
    // drag-and-drop, automatic slot selection, and equipment highlighting.
    internal static EquipmentType ModuleEquipmentType { get; private set; } = EquipmentType.None;
#endif

    public static void Register()
    {
        var info = PrefabInfo
            .WithTechType(
                ClassId,
                "Mobile Resource Scanner Module",
#if BELOWZERO
                "Resource tracking system for the Seatruck and Prawn Suit. Displays selected resources on the HUD.")
#else
                "Resource tracking system for the Seamoth and Prawn Suit. Displays selected resources on the HUD.")
#endif
            .WithIcon(IconLoader.LoadOrFallback("MobileScannerModule.png", TechType.MapRoomHUDChip))
            .WithSizeInInventory(new Vector2int(1, 1));

        var prefab = new CustomPrefab(info);
#if BELOWZERO
        prefab.SetGameObject(new CloneTemplate(info, TechType.ExosuitJetUpgradeModule));
#else
        prefab.SetGameObject(new CloneTemplate(info, TechType.VehiclePowerUpgradeModule));
#endif
        prefab.SetPdaGroupCategory(TechGroup.VehicleUpgrades, TechCategory.VehicleUpgrades);
        prefab.SetUnlock(TechType.BaseMapRoom);
#if BELOWZERO
        ModuleEquipmentType = EnumHandler.AddEntry<EquipmentType>(ClassId).Value;
        prefab.SetEquipment(ModuleEquipmentType)
#else
        prefab.SetEquipment(EquipmentType.VehicleModule)
#endif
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
#if BELOWZERO
            .WithFabricatorType(CraftTree.Type.Workbench)
#else
            .WithFabricatorType(CraftTree.Type.SeamothUpgrades)
            .WithStepsToFabricatorTab("CommonModules")
#endif
            .WithCraftingTime(5f);

        prefab.Register();
        TechType = info.TechType;
        InferiusQoL.CreativeModeUnlocks.UnlockOnStart(
            Category.MobileScanner,
            "Mobile Resource Scanner vehicle module",
            TechType);
        CraftDataHandler.SetEnergyCost(TechType, 0f);

        QoLLog.Info(Category.MobileScanner,
            $"Registered Mobile Resource Scanner vehicle module as {TechType}");
    }

    public static bool IsScannerModule(TechType techType)
    {
        return TechType != TechType.None && techType == TechType;
    }

#if BELOWZERO
    [HarmonyPatch(typeof(Equipment), nameof(Equipment.IsCompatible))]
    private static class ScannerModuleEquipmentCompatibilityPatch
    {
        private static void Postfix(EquipmentType itemType, EquipmentType slotType, ref bool __result)
        {
            if (ModuleEquipmentType != EquipmentType.None && itemType == ModuleEquipmentType)
                __result = slotType == EquipmentType.ExosuitModule || slotType == EquipmentType.SeaTruckModule;
        }
    }
#endif
}
