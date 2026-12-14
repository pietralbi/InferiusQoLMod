namespace InferiusQoL.Features.ExosuitSpeed;

using System;
using System.Collections.Generic;
using InferiusQoL.Config;
using InferiusQoL.Logging;
using InferiusQoL.Localization;
using Nautilus.Assets;
using Nautilus.Assets.Gadgets;
using Nautilus.Assets.PrefabTemplates;
using Nautilus.Crafting;

public enum ExosuitSpeedTier
{
    None = 0,
    MK1 = 1,
    MK2 = 2,
    MK3 = 3
}

/// <summary>
/// Registers passive Prawn Suit speed module tiers.
/// </summary>
public static class ExosuitSpeedItems
{
    private const string CraftTreeTab = "ExosuitSpeedMenu";
    private const float CraftingTimeSeconds = 5f;

    private const string MK1ClassId = "InferiusExosuitSpeedMK1";
    private const string MK2ClassId = "InferiusExosuitSpeedMK2";
    private const string MK3ClassId = "InferiusExosuitSpeedMK3";

    private static readonly TierDefinition[] RegistrationOrder =
    {
        new TierDefinition(
            ExosuitSpeedTier.MK1,
            MK1ClassId,
            "Prawn Suit Speed Module MK1",
            "Increases Prawn Suit movement speed and jet thrust. Additional power required.",
            "ExosuitSpeedMK1.png",
            () => TechType.Exosuit,
            CreateMK1Recipe,
            CraftTree.Type.SeamothUpgrades,
            "ExosuitModules"),
        new TierDefinition(
            ExosuitSpeedTier.MK2,
            MK2ClassId,
            "Prawn Suit Speed Module MK2",
            "Improved Prawn Suit propulsion with increased movement speed, jet thrust and power consumption.",
            "ExosuitSpeedMK2.png",
            () => MK1,
            CreateMK2Recipe,
            CraftTree.Type.Workbench,
            CraftTreeTab),
        new TierDefinition(
            ExosuitSpeedTier.MK3,
            MK3ClassId,
            "Prawn Suit Speed Module MK3",
            "High-output Prawn Suit propulsion with substantial movement, jet thrust and power consumption increases.",
            "ExosuitSpeedMK3.png",
            () => MK2,
            CreateMK3Recipe,
            CraftTree.Type.Workbench,
            CraftTreeTab),
    };

    public static TechType MK1 { get; private set; } = TechType.None;
    public static TechType MK2 { get; private set; } = TechType.None;
    public static TechType MK3 { get; private set; } = TechType.None;

    public static void Register()
    {
        if (Plugin.HasRadialMenu)
            ExosuitMobilityCrafting.EnsureWorkbenchTab();

        foreach (var definition in RegistrationOrder)
            SetTechType(definition.Tier, RegisterTier(definition));

        InferiusQoL.CreativeModeUnlocks.UnlockOnStart(
            Category.Exosuit,
            "Prawn Suit Speed tiers",
            MK1,
            MK2,
            MK3);

        QoLLog.Info(Category.Exosuit,
            $"Registered Exosuit Speed tiers: MK1={MK1}, MK2={MK2}, MK3={MK3}");
    }

    public static float GetSpeedMultiplier(Exosuit exosuit, InferiusConfig cfg)
    {
        return GetModuleStats(exosuit, cfg).speedMultiplier;
    }

    public static (float speedMultiplier, float energyMultiplier) GetModuleStats(Exosuit exosuit, InferiusConfig cfg)
    {
        if (exosuit == null || exosuit.modules == null) return (1f, 1f);

        float speedBonus = 0f;
        float energyBonus = 0f;
        AddBonus(MK1, cfg.ExosuitSpeedMK1Multiplier, cfg.ExosuitSpeedMK1EnergyMultiplier);
        AddBonus(MK2, cfg.ExosuitSpeedMK2Multiplier, cfg.ExosuitSpeedMK2EnergyMultiplier);
        AddBonus(MK3, cfg.ExosuitSpeedMK3Multiplier, cfg.ExosuitSpeedMK3EnergyMultiplier);
        return (Math.Max(1f, 1f + speedBonus), Math.Max(1f, 1f + energyBonus));

        void AddBonus(TechType techType, float speedMultiplier, float energyMultiplier)
        {
            if (techType == TechType.None) return;
            int count = exosuit.modules.GetCount(techType);
            if (count <= 0) return;
            speedBonus += Math.Max(0f, speedMultiplier - 1f) * count;
            energyBonus += Math.Max(0f, energyMultiplier - 1f) * count;
        }
    }

    private static TechType RegisterTier(TierDefinition definition)
    {
        var info = PrefabInfo.WithTechType(
            definition.ClassId,
            definition.DisplayName,
            definition.Description);
        info.WithIcon(InferiusQoL.Assets.IconLoader.LoadOptionalOrFallback(
            definition.IconFile,
            TechType.VehiclePowerUpgradeModule));

        var prefab = new CustomPrefab(info);
        prefab.SetGameObject(new CloneTemplate(info, TechType.VehiclePowerUpgradeModule));
        prefab.SetPdaGroupCategory(TechGroup.VehicleUpgrades, TechCategory.VehicleUpgrades);
        prefab.SetUnlock(definition.UnlockAfter());

        var crafting = prefab.SetRecipe(definition.Recipe())
            .WithFabricatorType(definition.Fabricator)
            .WithCraftingTime(CraftingTimeSeconds);
        if (definition.Fabricator != CraftTree.Type.Workbench || Plugin.HasRadialMenu)
            crafting.WithStepsToFabricatorTab(definition.FabricatorTab);

        prefab.SetEquipment(EquipmentType.VehicleModule)
            .WithQuickSlotType(QuickSlotType.Passive);

        prefab.Register();
        return info.TechType;
    }

    private static void SetTechType(ExosuitSpeedTier tier, TechType techType)
    {
        switch (tier)
        {
            case ExosuitSpeedTier.MK1:
                MK1 = techType;
                break;
            case ExosuitSpeedTier.MK2:
                MK2 = techType;
                break;
            case ExosuitSpeedTier.MK3:
                MK3 = techType;
                break;
        }
    }

    private static RecipeData CreateMK1Recipe() => new RecipeData
    {
        craftAmount = 1,
        Ingredients = new List<Ingredient>
        {
            new Ingredient(TechType.CopperWire, 1),
            new Ingredient(TechType.WiringKit, 1),
            new Ingredient(TechType.HydrochloricAcid, 1),
        }
    };

    private static RecipeData CreateMK2Recipe() => new RecipeData
    {
        craftAmount = 1,
        Ingredients = new List<Ingredient>
        {
            new Ingredient(MK1, 1),
            new Ingredient(TechType.CopperWire, 2),
            new Ingredient(TechType.AdvancedWiringKit, 1),
            new Ingredient(TechType.Polyaniline, 1),
        }
    };

    private static RecipeData CreateMK3Recipe() => new RecipeData
    {
        craftAmount = 1,
        Ingredients = new List<Ingredient>
        {
            new Ingredient(MK2, 1),
            new Ingredient(TechType.ComputerChip, 1),
            new Ingredient(TechType.AdvancedWiringKit, 1),
            new Ingredient(TechType.UraniniteCrystal, 3),
            new Ingredient(TechType.Benzene, 1),
        }
    };

    private sealed class TierDefinition
    {
        public TierDefinition(
            ExosuitSpeedTier tier,
            string classId,
            string displayName,
            string description,
            string iconFile,
            Func<TechType> unlockAfter,
            Func<RecipeData> recipe,
            CraftTree.Type fabricator,
            string fabricatorTab)
        {
            Tier = tier;
            ClassId = classId;
            DisplayName = displayName;
            Description = description;
            IconFile = iconFile;
            UnlockAfter = unlockAfter;
            Recipe = recipe;
            Fabricator = fabricator;
            FabricatorTab = fabricatorTab;
        }

        public ExosuitSpeedTier Tier { get; }
        public string ClassId { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public string IconFile { get; }
        public Func<TechType> UnlockAfter { get; }
        public Func<RecipeData> Recipe { get; }
        public CraftTree.Type Fabricator { get; }
        public string FabricatorTab { get; }
    }
}
