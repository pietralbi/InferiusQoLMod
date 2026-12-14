namespace InferiusQoL.Features.ExosuitSpeed;

using System.Collections.Generic;
using InferiusQoL.Config;
using InferiusQoL.Logging;
using Nautilus.Assets;
using Nautilus.Assets.Gadgets;
using Nautilus.Assets.PrefabTemplates;
using Nautilus.Crafting;
using Nautilus.Handlers;

public static class ExosuitJumpJetModule
{
    public const string ClassId = "InferiusUpgradedJumpJetModule";

    private const float VanillaStandardHoverForce = 6.5f;
    private const float VanillaAdvancedHoverForce = 8.5f;
    private const float VanillaStandardJumpForce = 5f;
    private const float VanillaAdvancedJumpForce = 7f;
    private const float VanillaStandardAirControl = 0.22f;
    private const float VanillaAdvancedAirControl = 0.3f;

    public static TechType TechType { get; private set; } = TechType.None;

    public static void Register()
    {
        if (Plugin.HasRadialMenu)
            ExosuitMobilityCrafting.EnsureWorkbenchTab();

        var info = PrefabInfo.WithTechType(
            ClassId,
            "Prawn Suit Jump Jet Upgrade MK2",
            "Enhanced Prawn Suit jump jets with greater lift and maneuverability. Consumes thrust reserves more rapidly.");
        info.WithIcon(InferiusQoL.Assets.IconLoader.LoadOrFallback(
            "UpgradedJumpJetModule.png",
            TechType.ExosuitJetUpgradeModule));

        var prefab = new CustomPrefab(info);
        prefab.SetGameObject(new CloneTemplate(info, TechType.ExosuitJetUpgradeModule));
        prefab.SetPdaGroupCategory(TechGroup.VehicleUpgrades, TechCategory.VehicleUpgrades);
        prefab.SetUnlock(TechType.ExosuitJetUpgradeModule);
        prefab.SetEquipment(EquipmentType.VehicleModule)
            .WithQuickSlotType(QuickSlotType.Passive);

        var crafting = prefab.SetRecipe(new RecipeData
            {
                craftAmount = 1,
                Ingredients = new List<Ingredient>
                {
                    new Ingredient(TechType.ExosuitJetUpgradeModule, 1),
#if BELOWZERO
                    // BZ has no Speed modules to support MK2; offer it before Crystal Caves.
                    new Ingredient(TechType.Nickel, 2),
                    new Ingredient(TechType.AluminumOxide, 1),
#else
                    new Ingredient(TechType.Sulphur, 2),
                    new Ingredient(TechType.Kyanite, 1),
#endif
                    new Ingredient(TechType.Titanium, 2),
                }
            })
            .WithFabricatorType(CraftTree.Type.Workbench)
            .WithCraftingTime(5f);
        if (Plugin.HasRadialMenu)
            crafting.WithStepsToFabricatorTab(ExosuitMobilityCrafting.WorkbenchTab);

        prefab.Register();
        TechType = info.TechType;
        InferiusQoL.CreativeModeUnlocks.UnlockOnStart(
            Category.Exosuit,
            "Prawn Suit Jump Jet Upgrade MK2",
            TechType);
        CraftDataHandler.SetBackgroundType(TechType, CraftData.BackgroundType.Normal);

        QoLLog.Info(Category.Exosuit, $"Registered Prawn Suit Jump Jet Upgrade MK2 as {TechType}");
    }

    public static bool IsEnabled => InferiusConfig.Instance.ExosuitJumpJetEnabled && TechType != TechType.None;

    public static bool IsEquipped(Exosuit exosuit)
    {
        return IsEnabled && exosuit != null && exosuit.modules != null && exosuit.modules.GetCount(TechType) > 0;
    }

    public static bool HasAnyJumpJetUpgrade(Exosuit exosuit)
    {
        return exosuit != null
            && exosuit.modules != null
            && (exosuit.modules.GetCount(TechType.ExosuitJetUpgradeModule) > 0 || IsEquipped(exosuit));
    }

    public static float GetHoverJetForce(Exosuit exosuit, InferiusConfig cfg)
    {
        if (IsEquipped(exosuit))
            return VanillaAdvancedHoverForce * cfg.ExosuitJumpJetHoverMultiplier;
        return exosuit != null && exosuit.jumpJetsUpgraded ? VanillaAdvancedHoverForce : VanillaStandardHoverForce;
    }

    public static float GetJumpForce(Exosuit exosuit, InferiusConfig cfg)
    {
        if (IsEquipped(exosuit))
            return VanillaAdvancedJumpForce * cfg.ExosuitJumpJetImpulseMultiplier;
        return exosuit != null && exosuit.jumpJetsUpgraded ? VanillaAdvancedJumpForce : VanillaStandardJumpForce;
    }

    public static float GetAirControl(Exosuit exosuit, InferiusConfig cfg)
    {
        if (IsEquipped(exosuit))
            return VanillaAdvancedAirControl * cfg.ExosuitJumpJetAirControlMultiplier;
        return exosuit != null && exosuit.jumpJetsUpgraded ? VanillaAdvancedAirControl : VanillaStandardAirControl;
    }

    public static float GetVanillaHoverForceForCurrentState(Exosuit exosuit)
    {
        return exosuit != null && exosuit.jumpJetsUpgraded ? VanillaAdvancedHoverForce : VanillaStandardHoverForce;
    }

    public static float GetVanillaJumpForceForCurrentState(Exosuit exosuit)
    {
        return exosuit != null && exosuit.jumpJetsUpgraded ? VanillaAdvancedJumpForce : VanillaStandardJumpForce;
    }
}
