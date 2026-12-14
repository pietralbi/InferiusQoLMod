namespace InferiusQoL;

internal static class GameModeCompatibility
{
    internal static bool RequiresIngredients()
    {
#if BELOWZERO
        return GetBelowZeroOptionOrDefault(GameOption.CraftingRequiresResources, defaultValue: true);
#else
        return GameModeUtils.RequiresIngredients();
#endif
    }

    internal static bool RequiresPower()
    {
#if BELOWZERO
        return GetBelowZeroOptionOrDefault(GameOption.TechnologyRequiresPower, defaultValue: true);
#else
        return GameModeUtils.RequiresPower();
#endif
    }

#if BELOWZERO
    private static bool GetBelowZeroOptionOrDefault(GameOption option, bool defaultValue)
    {
        // Plugins register items in Awake, before BZ has initialized its current
        // game-mode options. GameModeManager.GetOption dereferences that state and
        // throws at this point. Treat the main-menu/startup phase as Survival;
        // callers during an active game still receive the actual option value.
        try
        {
            return GameModeManager.GetOption<bool>(option);
        }
        catch (System.NullReferenceException)
        {
            return defaultValue;
        }
    }
#endif
}
