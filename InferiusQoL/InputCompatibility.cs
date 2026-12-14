namespace InferiusQoL;

internal static class InputCompatibility
{
    internal static bool IsRebinding
    {
        get
        {
#if BELOWZERO
            return GameInput.IsScanningInput();
#else
            return GameInput.IsRebinding;
#endif
        }
    }

    internal static bool IsInitialized
    {
        get
        {
#if BELOWZERO
            return uGUI.isInitialized;
#else
            return GameInput.IsInitialized;
#endif
        }
    }

    internal static string FormatButton(GameInput.Button button, bool allBindingSets = false)
    {
#if BELOWZERO
        return uGUI.FormatButton(button, allBindingSets);
#else
        return GameInput.FormatButton(button, allBindingSets);
#endif
    }
}
