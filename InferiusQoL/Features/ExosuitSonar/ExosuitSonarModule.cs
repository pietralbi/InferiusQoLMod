namespace InferiusQoL.Features.ExosuitSonar;

using System.Collections.Generic;
using HarmonyLib;
using InferiusQoL.Features.Audio;
using InferiusQoL.Logging;
using Nautilus.Assets;
using Nautilus.Assets.Gadgets;
using Nautilus.Assets.PrefabTemplates;
using Nautilus.Crafting;
using Nautilus.Handlers;
using UnityEngine;

public static class ExosuitSonarModule
{
    public const string ClassId = "InferiusExosuitSonarModule";

    private const float VanillaSonarCooldownSeconds = 5f;

    public static TechType TechType { get; private set; } = TechType.None;

    public static void Register()
    {
        var info = PrefabInfo.WithTechType(
            ClassId,
            "Prawn Suit Sonar",
            "A dedicated system for detecting and displaying topographical data on the HUD.");
        info.WithIcon(InferiusQoL.Assets.IconLoader.LoadOptionalOrFallback(
            "ExosuitSonarModule.png",
            TechType.SeamothSonarModule));

        var prefab = new CustomPrefab(info);
        prefab.SetGameObject(new CloneTemplate(info, TechType.SeamothSonarModule));
        prefab.SetPdaGroupCategory(TechGroup.VehicleUpgrades, TechCategory.VehicleUpgrades);
        prefab.SetUnlock(TechType.SeamothSonarModule);
        prefab.SetEquipment(EquipmentType.VehicleModule)
            .WithQuickSlotType(QuickSlotType.Instant);

        prefab.SetRecipe(CreateRecipe())
            .WithFabricatorType(CraftTree.Type.SeamothUpgrades)
            .WithStepsToFabricatorTab("ExosuitModules")
            .WithCraftingTime(5f);

        prefab.Register();
        TechType = info.TechType;
        InferiusQoL.CreativeModeUnlocks.UnlockOnStart(
            Category.Exosuit,
            "Prawn Suit Sonar Module",
            TechType);
        CopyVanillaEnergyCost();

        QoLLog.Info(Category.Exosuit, $"Registered Prawn Suit Sonar Module as {TechType}");
    }

    private static RecipeData CreateRecipe()
    {
        var ingredients = TechData.GetIngredients(TechType.SeamothSonarModule);
        if (ingredients != null && ingredients.Count > 0)
        {
            return new RecipeData
            {
                craftAmount = TechData.GetCraftAmount(TechType.SeamothSonarModule),
                Ingredients = new List<Ingredient>(ingredients),
            };
        }

        QoLLog.Warning(Category.Exosuit, "Could not read vanilla Seamoth sonar recipe; using known fallback recipe.");
        return new RecipeData
        {
            craftAmount = 1,
            Ingredients = new List<Ingredient>
            {
                new Ingredient(TechType.ComputerChip, 1),
                new Ingredient(TechType.Magnetite, 2),
            },
        };
    }

    private static void CopyVanillaEnergyCost()
    {
        if (!TechData.GetEnergyCost(TechType.SeamothSonarModule, out var energyCost))
        {
            return;
        }

        CraftDataHandler.SetEnergyCost(TechType, energyCost);
    }

    private static void UseOnExosuit(Exosuit exosuit, int slotID)
    {
        PlaySonarSound(exosuit);
        SNCameraRoot.main.SonarPing();
        exosuit.quickSlotTimeUsed[slotID] = Time.time;
        exosuit.quickSlotCooldown[slotID] = VanillaSonarCooldownSeconds;
    }

    private static void PlaySonarSound(Exosuit exosuit)
    {
        VanillaSonarAudio.Play(
            VanillaSonarAudio.GetSeamothSonarAsset(),
            ((Component)exosuit).transform.position);
    }

    [HarmonyPatch(typeof(Vehicle), nameof(Vehicle.OnUpgradeModuleUse))]
    private static class VehicleOnUpgradeModuleUsePatch
    {
        public static bool Prefix(Vehicle __instance, TechType techType, int slotID)
        {
            if (TechType == TechType.None || techType != TechType || __instance is not Exosuit exosuit)
            {
                return true;
            }

            UseOnExosuit(exosuit, slotID);
            return false;
        }
    }
}
