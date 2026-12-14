#if BELOWZERO
// The obsolete native TechType is intentionally restored; BZ still ships its assets.
#pragma warning disable CS0612
namespace InferiusQoL.Features.StasisRifle;

using System.Collections.Generic;
using InferiusQoL.Config;
using InferiusQoL.Logging;
using Nautilus.Crafting;
using Nautilus.Handlers;

internal static class StasisRifleFeature
{
    internal static bool Registered { get; private set; }

    internal static void Register()
    {
        if (Registered || !InferiusConfig.Instance.StasisRifleEnabled) return;

        // BZ retains the native StasisRifle prefab, class-ID mapping, icon,
        // battery mixin and StasisSphere. Reuse its TechType for save compatibility.
        // Restore SN1's recipe (BZ's unused recipe only asks for one magnetite).
        CraftDataHandler.SetRecipeData(TechType.StasisRifle, new RecipeData
        {
            craftAmount = 1,
            Ingredients = new List<Ingredient>
            {
                new Ingredient(TechType.ComputerChip, 1),
                new Ingredient(TechType.Battery, 1),
                new Ingredient(TechType.Magnetite, 2),
                new Ingredient(TechType.Titanium, 1)
            }
        });
        CraftDataHandler.SetItemSize(TechType.StasisRifle, 2, 2);
        CraftDataHandler.SetEquipmentType(TechType.StasisRifle, EquipmentType.Hand);
        CraftDataHandler.SetQuickSlotType(TechType.StasisRifle, QuickSlotType.Selectable);
        CraftDataHandler.SetCraftingTime(TechType.StasisRifle, 5f);
        CraftDataHandler.AddToGroup(TechGroup.Personal, TechCategory.Tools, TechType.StasisRifle);
        CraftTreeHandler.AddCraftingNode(CraftTree.Type.Fabricator, TechType.StasisRifle, "Personal", "Tools");

        // Compound unlocks run when known tech is restored as well as when a new
        // blueprint is learned. Analysis-only unlocks would miss existing saves.
        // This also includes the rifle in the native Creative unlock-all list.
        KnownTechHandler.SetCompoundUnlock(TechType.StasisRifle,
            new List<TechType> { TechType.Workbench, TechType.RadioTowerPPU });
        Registered = true;
        QoLLog.Info(Category.Core, "Enabled native Below Zero Stasis Rifle; requires Modification Station and Parallel Processing Unit blueprints.");
    }
}
#pragma warning restore CS0612
#endif
