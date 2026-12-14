namespace InferiusQoL.Features.TankWelder;

using System.Collections.Generic;
using InferiusQoL.Config;
using InferiusQoL.Logging;
using Nautilus.Assets;
using Nautilus.Assets.Gadgets;
using Nautilus.Assets.PrefabTemplates;
using Nautilus.Crafting;
using UnityEngine;

public enum MergedTankTier
{
    None = 0,
    T1 = 1,
    T2 = 2,
    T3 = 3,
    T4 = 4
}

/// <summary>
/// 4 merged oxygen tank tiers. Each uses the HighCapacityTank model, and its
/// capacity is set from two Ultra High Capacity Tanks when the prefab spawns through the
/// CloneTemplate.ModifyPrefab delegate. A Harmony patch on Oxygen.Awake did not
/// run on the cloned prefab.
///
/// Progression:
///   T1 - unlocked with the Ultra High Capacity Tank blueprint (2 tanks + WiringKit)
///   T2 - unlocked after T1                 (T1 + AdvWiring + Magnetite/Ruby)
///   T3 - unlocked after T2                 (T2 + Polyaniline + Nickel)
///   T4 - unlocked after T3, lightweight with no speed penalty
/// </summary>
public static class TankWelderItems
{
    private const string CraftTreeTab = "TankWelderMenu";
    private const float CraftingTimeSeconds = 8f;

    private const string T1ClassId = "InferiusMergedTankT1";
    private const string T2ClassId = "InferiusMergedTankT2";
    private const string T3ClassId = "InferiusMergedTankT3";
    private const string T4ClassId = "InferiusMergedTankT4";

    public static TechType MergedTankT1 { get; private set; } = TechType.None;
    public static TechType MergedTankT2 { get; private set; } = TechType.None;
    public static TechType MergedTankT3 { get; private set; } = TechType.None;
    public static TechType MergedTankT4 { get; private set; } = TechType.None;

    public static void RegisterTabs()
    {
        if (!Plugin.HasRadialMenu) return;

        var label = InferiusQoL.Localization.L.GetOrFallback(
            "InferiusQoL.Tab.TankWelder",
            "Merged Tanks");
        QoLLog.Info(Category.TankWelder,
            $"Adding craft tree tab '{CraftTreeTab}' with label '{label}' to Workbench");
        Nautilus.Handlers.CraftTreeHandler.AddTabNode(
            CraftTree.Type.Workbench,
            CraftTreeTab,
            label,
            SpriteManager.Get(TechType.HighCapacityTank));
    }

    public static void Register()
    {
        MergedTankT1 = RegisterMergedTank(
            classId: T1ClassId,
            displayName: "Merged Ultra Tank MK1",
            description: "Combined-cylinder oxygen supply. Highly compressed breathable air.",
            unlockAfter: TechType.HighCapacityTank,
            tier: MergedTankTier.T1,
            lightweight: false,
            recipe: new RecipeData
            {
                craftAmount = 1,
                Ingredients = new List<Ingredient>
                {
                    new Ingredient(TechType.HighCapacityTank, 2),
                    new Ingredient(TechType.WiringKit, 1),
                }
            });

        MergedTankT2 = RegisterMergedTank(
            classId: T2ClassId,
            displayName: "Merged Ultra Tank MK2",
            description: "Reinforced combined-cylinder oxygen supply with increased storage pressure.",
            unlockAfter: MergedTankT1,
            tier: MergedTankTier.T2,
            lightweight: false,
            recipe: new RecipeData
            {
                craftAmount = 1,
                Ingredients = new List<Ingredient>
                {
                    new Ingredient(MergedTankT1, 1),
                    new Ingredient(TechType.AdvancedWiringKit, 1),
#if BELOWZERO
                    // BZ Magnetite is a scarce detour; Ruby fits this intermediate tier.
                    new Ingredient(TechType.AluminumOxide, 2),
#else
                    new Ingredient(TechType.Magnetite, 1),
#endif
                }
            });

        MergedTankT3 = RegisterMergedTank(
            classId: T3ClassId,
            displayName: "Merged Ultra Tank MK3",
            description: "Advanced combined-cylinder oxygen supply. Maximum air compression.",
            unlockAfter: MergedTankT2,
            tier: MergedTankTier.T3,
            lightweight: false,
            recipe: new RecipeData
            {
                craftAmount = 1,
                Ingredients = new List<Ingredient>
                {
                    new Ingredient(MergedTankT2, 1),
                    new Ingredient(TechType.Polyaniline, 1),
                    new Ingredient(TechType.Nickel, 2),
                }
            });

        MergedTankT4 = RegisterMergedTank(
            classId: T4ClassId,
            displayName: "Lightweight Merged Ultra Tank",
            description: "Lightweight composite oxygen supply. Maximum air compression with unrestricted maneuverability.",
            unlockAfter: MergedTankT3,
            tier: MergedTankTier.T4,
            lightweight: true,
            recipe: new RecipeData
            {
                craftAmount = 1,
                Ingredients = new List<Ingredient>
                {
                    new Ingredient(MergedTankT3, 1),
                    new Ingredient(TechType.Aerogel, 2),
                    new Ingredient(TechType.Kyanite, 1),
                    new Ingredient(TechType.Polyaniline, 1),
                }
            });

        InferiusQoL.CreativeModeUnlocks.UnlockOnStart(
            Category.TankWelder,
            "Merged Tanks",
            MergedTankT1,
            MergedTankT2,
            MergedTankT3,
            MergedTankT4);

        QoLLog.Info(Category.TankWelder,
            $"Registered Merged Tanks: T1={MergedTankT1}, T2={MergedTankT2}, T3={MergedTankT3}, T4={MergedTankT4}");
    }

    private static TechType RegisterMergedTank(
        string classId,
        string displayName,
        string description,
        TechType unlockAfter,
        MergedTankTier tier,
        bool lightweight,
        RecipeData recipe)
    {
        var info = PrefabInfo.WithTechType(classId, displayName, description);
        var iconFile = classId switch
        {
            T1ClassId => "TankMK1.png",
            T2ClassId => "TankMK2.png",
            T3ClassId => "TankMK3.png",
            T4ClassId => "TankMK4.png",
            _ => null,
        };
        info.WithIcon(iconFile != null
            ? InferiusQoL.Assets.IconLoader.LoadOrFallback(iconFile, TechType.HighCapacityTank)
            : SpriteManager.Get(TechType.HighCapacityTank));

        // Explicit inventory size (vanilla Ultra High Capacity Tank = 3x3). Without this,
        // Nautilus defaults to 1x1 for custom TechTypes.
        info.WithSizeInInventory(new Vector2int(3, 3));

        var prefab = new CustomPrefab(info);

        var cloneTemplate = new CloneTemplate(info, TechType.HighCapacityTank)
        {
            // Read live settings when preparing a prefab, not a multiplier captured at startup.
            ModifyPrefab = (obj) => ConfigureMergedTankPrefab(obj, classId, tier, lightweight),
        };
        prefab.SetGameObject(cloneTemplate);

        prefab.SetPdaGroupCategory(TechGroup.Personal, TechCategory.Equipment);
        prefab.SetUnlock(unlockAfter);
        var crafting = prefab.SetRecipe(recipe)
            .WithFabricatorType(CraftTree.Type.Workbench)
            .WithCraftingTime(CraftingTimeSeconds);
        if (Plugin.HasRadialMenu)
            crafting.WithStepsToFabricatorTab(CraftTreeTab);
        prefab.SetEquipment(EquipmentType.Tank)
            .WithQuickSlotType(QuickSlotType.Passive);

        prefab.Register();
        return info.TechType;
    }

    private static void ConfigureMergedTankPrefab(GameObject obj, string classId, MergedTankTier tier, bool lightweight)
    {
        var oxygen = obj.GetComponent<Oxygen>();
        if (oxygen == null)
        {
            QoLLog.Error(Category.TankWelder, $"ModifyPrefab {classId}: Oxygen component NOT FOUND on prefab!");
            return;
        }

        MergedTankCapacity.Apply(oxygen, tier, InferiusConfig.Instance);

        QoLLog.Info(Category.TankWelder,
            $"ModifyPrefab {classId}: {oxygen.oxygenCapacity:0.0} oxygen (lightweight={lightweight})");
    }
}
