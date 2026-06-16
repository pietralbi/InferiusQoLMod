namespace InferiusQoL.Features.ExosuitSpeed;

using InferiusQoL.Localization;
using Nautilus.Crafting;

internal static class ExosuitMobilityCrafting
{
    public const string WorkbenchTab = "ExosuitSpeedMenu";

    private static bool _registered;

    public static void EnsureWorkbenchTab()
    {
        if (_registered) return;

        var label = L.GetOrFallback(
            "InferiusQoL.Tab.ExosuitMobilityUpgrades",
            "Prawn Suit Mobility Upgrades");
        Nautilus.Handlers.CraftTreeHandler.AddTabNode(
            CraftTree.Type.Workbench,
            WorkbenchTab,
            label,
            SpriteManager.Get(TechType.ExosuitJetUpgradeModule));
        _registered = true;
    }
}
