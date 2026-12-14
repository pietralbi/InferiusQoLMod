namespace InferiusQoL.Features.SeamothTurbo;

using System;
using System.Collections.Generic;
using InferiusQoL.Config;
using InferiusQoL.Logging;
using InferiusQoL.Localization;
using Nautilus.Assets;
using Nautilus.Assets.Gadgets;
using Nautilus.Assets.PrefabTemplates;
using Nautilus.Crafting;

public enum TurboTier
{
    None = 0,
    MK1 = 1,
    MK2 = 2,
    MK3 = 3
}

/// <summary>
/// Registers all three Seamoth Turbo module tiers.
/// </summary>
public static class SeamothTurboItems
{
    private const string CraftTreeTab = "SeamothTurboMenu";
    private const float CraftingTimeSeconds = 5f;

    private const string MK1ClassId = "InferiusSeamothTurboMK1";
    private const string MK2ClassId = "InferiusSeamothTurboMK2";
    private const string MK3ClassId = "InferiusSeamothTurboMK3";

    private static readonly TierDefinition[] RegistrationOrder =
    {
        new TierDefinition(
            TurboTier.MK1,
            MK1ClassId,
            "Seamoth Turbo Module MK1",
            "Increases Seamoth speed while boosting. Additional power required.",
            "SeaTurboMK1.png",
            TechType.SeamothSolarCharge,
            TechType.SeamothSolarCharge,
            () => TechType.Seamoth,
            CreateMK1Recipe,
            CraftTree.Type.SeamothUpgrades,
            "SeamothModules",
            cfg => cfg.SeamothTurboMK1SpeedMultiplier,
            cfg => cfg.SeamothTurboMK1EnergyMultiplier),
        new TierDefinition(
            TurboTier.MK2,
            MK2ClassId,
            "Seamoth Turbo Module MK2",
            "Improved Seamoth propulsion with greater boost speed and power consumption.",
            "SeaTurboMK2.png",
            TechType.SeamothElectricalDefense,
            TechType.SeamothSolarCharge,
            () => MK1,
            CreateMK2Recipe,
            CraftTree.Type.Workbench,
            CraftTreeTab,
            cfg => cfg.SeamothTurboMK2SpeedMultiplier,
            cfg => cfg.SeamothTurboMK2EnergyMultiplier),
        new TierDefinition(
            TurboTier.MK3,
            MK3ClassId,
            "Seamoth Turbo Module MK3",
            "High-output Seamoth propulsion. Maximum boost speed with substantial power consumption.",
            "SeaTurboMK3.png",
            TechType.SeamothSonarModule,
            TechType.SeamothSolarCharge,
            () => MK2,
            CreateMK3Recipe,
            CraftTree.Type.Workbench,
            CraftTreeTab,
            cfg => cfg.SeamothTurboMK3SpeedMultiplier,
            cfg => cfg.SeamothTurboMK3EnergyMultiplier),
    };

    private static readonly TierDefinition[] EquippedPriority =
    {
        RegistrationOrder[2],
        RegistrationOrder[1],
        RegistrationOrder[0],
    };

    public static TechType MK1 { get; private set; } = TechType.None;
    public static TechType MK2 { get; private set; } = TechType.None;
    public static TechType MK3 { get; private set; } = TechType.None;

    public static void Register()
    {
        if (Plugin.HasRadialMenu)
            RegisterWorkbenchTab();

        foreach (var definition in RegistrationOrder)
            SetTechType(definition.Tier, RegisterTier(definition));

        InferiusQoL.CreativeModeUnlocks.UnlockOnStart(
            Category.Seamoth,
            "Seamoth Turbo tiers",
            MK1,
            MK2,
            MK3);

        QoLLog.Info(Category.Seamoth,
            $"Registered Seamoth Turbo tiers: MK1={MK1}, MK2={MK2}, MK3={MK3}");
    }

    private static void RegisterWorkbenchTab()
    {
        var label = L.GetOrFallback(
            "InferiusQoL.Tab.SeamothTurboUpgrades",
            "Seamoth Turbo Upgrades");
        Nautilus.Handlers.CraftTreeHandler.AddTabNode(
            CraftTree.Type.Workbench,
            CraftTreeTab,
            label,
            SpriteManager.Get(TechType.SeamothElectricalDefense));
    }

    private static TechType RegisterTier(TierDefinition definition)
    {
        var info = PrefabInfo.WithTechType(
            definition.ClassId,
            definition.DisplayName,
            definition.Description);
        info.WithIcon(InferiusQoL.Assets.IconLoader.LoadOrFallback(
            definition.IconFile,
            definition.IconFallback));

        var prefab = new CustomPrefab(info);
        prefab.SetGameObject(new CloneTemplate(info, definition.CloneFrom));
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

    public static TurboTier GetEquippedTier(SeaMoth seamoth)
    {
        if (seamoth == null || seamoth.modules == null) return TurboTier.None;

        foreach (var definition in EquippedPriority)
        {
            var techType = GetTechType(definition.Tier);
            if (techType != TechType.None && seamoth.modules.GetCount(techType) > 0)
                return definition.Tier;
        }

        return TurboTier.None;
    }

    public static (float speedMult, float energyMult) GetTierValues(TurboTier tier, InferiusConfig cfg)
    {
        var definition = FindDefinition(tier);
        return definition == null
            ? (1f, 1f)
            : (definition.SpeedMultiplier(cfg), definition.EnergyMultiplier(cfg));
    }

    public static TechType GetTechType(TurboTier tier) => tier switch
    {
        TurboTier.MK1 => MK1,
        TurboTier.MK2 => MK2,
        TurboTier.MK3 => MK3,
        _ => TechType.None,
    };

    private static void SetTechType(TurboTier tier, TechType techType)
    {
        switch (tier)
        {
            case TurboTier.MK1:
                MK1 = techType;
                break;
            case TurboTier.MK2:
                MK2 = techType;
                break;
            case TurboTier.MK3:
                MK3 = techType;
                break;
        }
    }

    private static TierDefinition? FindDefinition(TurboTier tier)
    {
        foreach (var definition in RegistrationOrder)
        {
            if (definition.Tier == tier)
                return definition;
        }

        return null;
    }

    private static RecipeData CreateMK1Recipe() => new RecipeData
    {
        craftAmount = 1,
        Ingredients = new List<Ingredient>
        {
            new Ingredient(TechType.Titanium, 2),
            new Ingredient(TechType.CopperWire, 1),
            new Ingredient(TechType.Magnetite, 1),
            new Ingredient(TechType.Lubricant, 1),
        }
    };

    private static RecipeData CreateMK2Recipe() => new RecipeData
    {
        craftAmount = 1,
        Ingredients = new List<Ingredient>
        {
            new Ingredient(MK1, 1),
            new Ingredient(TechType.AdvancedWiringKit, 1),
            new Ingredient(TechType.Magnetite, 2),
            new Ingredient(TechType.Aerogel, 1),
        }
    };

    private static RecipeData CreateMK3Recipe() => new RecipeData
    {
        craftAmount = 1,
        Ingredients = new List<Ingredient>
        {
            new Ingredient(MK2, 1),
            new Ingredient(TechType.Nickel, 2),
            new Ingredient(TechType.Sulphur, 2),
            new Ingredient(TechType.Polyaniline, 1),
        }
    };

    private sealed class TierDefinition
    {
        public TierDefinition(
            TurboTier tier,
            string classId,
            string displayName,
            string description,
            string iconFile,
            TechType iconFallback,
            TechType cloneFrom,
            Func<TechType> unlockAfter,
            Func<RecipeData> recipe,
            CraftTree.Type fabricator,
            string fabricatorTab,
            Func<InferiusConfig, float> speedMultiplier,
            Func<InferiusConfig, float> energyMultiplier)
        {
            Tier = tier;
            ClassId = classId;
            DisplayName = displayName;
            Description = description;
            IconFile = iconFile;
            IconFallback = iconFallback;
            CloneFrom = cloneFrom;
            UnlockAfter = unlockAfter;
            Recipe = recipe;
            Fabricator = fabricator;
            FabricatorTab = fabricatorTab;
            SpeedMultiplier = speedMultiplier;
            EnergyMultiplier = energyMultiplier;
        }

        public TurboTier Tier { get; }
        public string ClassId { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public string IconFile { get; }
        public TechType IconFallback { get; }
        public TechType CloneFrom { get; }
        public Func<TechType> UnlockAfter { get; }
        public Func<RecipeData> Recipe { get; }
        public CraftTree.Type Fabricator { get; }
        public string FabricatorTab { get; }
        public Func<InferiusConfig, float> SpeedMultiplier { get; }
        public Func<InferiusConfig, float> EnergyMultiplier { get; }
    }
}
