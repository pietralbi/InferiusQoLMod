namespace InferiusQoL;

using System.Collections.Generic;
using InferiusQoL.Logging;
using Nautilus.Handlers;

internal static class CreativeModeUnlocks
{
    public static bool IsCreativeLike => !GameModeCompatibility.RequiresIngredients();

    public static void UnlockOnStart(Category category, string label, params TechType[] techTypes)
    {
        if (!IsCreativeLike) return;

        var unlocked = new List<string>();
        foreach (var techType in techTypes)
        {
            if (techType == TechType.None) continue;
            KnownTechHandler.UnlockOnStart(techType);
            unlocked.Add(techType.ToString());
        }

        if (unlocked.Count > 0)
            QoLLog.Info(category, $"Creative mode detected: {label} unlock on start ({string.Join(", ", unlocked)})");
    }
}
