namespace InferiusQoL.Features;

using Nautilus.Assets;
using Nautilus.Assets.Gadgets;
using Nautilus.Crafting;
#if BELOWZERO
using Nautilus.Handlers;
#endif

internal static class CommonVehicleModuleCrafting
{
#if BELOWZERO
    internal const string CommonModulesTab = "InferiusCommonModules";
    private static bool _tabRegistered;
    private static void RegisterTabs()
    {
        if (_tabRegistered) return;

        var icon = SpriteManager.Get(SpriteManager.Group.Category, "SeamothUpgrades_CommonModules");
        CraftTreeHandler.AddTabNode(CraftTree.Type.Fabricator, CommonModulesTab, "Common Modules", icon, "Upgrades");
        CraftTreeHandler.AddTabNode(CraftTree.Type.SeamothUpgrades, CommonModulesTab, "Common Modules", icon);
        _tabRegistered = true;
    }

    internal static void AddNativeRecipe(TechType techType, RecipeData recipe)
    {
        RegisterTabs();
        CraftDataHandler.SetRecipeData(techType, recipe);
        CraftDataHandler.SetCraftingTime(techType, 5f);
        CraftTreeHandler.AddCraftingNode(CraftTree.Type.Fabricator, techType, "Upgrades", CommonModulesTab);
        CraftTreeHandler.AddCraftingNode(CraftTree.Type.SeamothUpgrades, techType, CommonModulesTab);
    }
#endif

    internal static void AddRecipe(CustomPrefab prefab, RecipeData recipe)
    {
#if BELOWZERO
        RegisterTabs();
        CraftTreeHandler.AddCraftingNode(CraftTree.Type.SeamothUpgrades, prefab.Info.TechType, CommonModulesTab);
#endif
        prefab.SetRecipe(recipe)
#if BELOWZERO
            .WithFabricatorType(CraftTree.Type.Fabricator)
            .WithStepsToFabricatorTab("Upgrades", CommonModulesTab)
#else
            .WithFabricatorType(CraftTree.Type.SeamothUpgrades)
            .WithStepsToFabricatorTab("CommonModules")
#endif
            .WithCraftingTime(5f);
    }
}
