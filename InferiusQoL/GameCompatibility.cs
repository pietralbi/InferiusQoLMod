namespace InferiusQoL;

using System;
using System.Collections.Generic;
using InferiusQoL.Config;
using InferiusQoL.Logging;

internal enum GameFeature
{
    InventoryStacking,
    ScrollableInventory,
    Backpacks,
    SeamothTurbo,
    ExosuitSpeed,
    ExosuitSonar,
    TankWelder,
    MobileResourceScanner,
}

internal static class GameCompatibility
{
#if BELOWZERO
    internal const bool IsBelowZero = true;
    internal const string GameName = "Subnautica: Below Zero";
    internal const bool SupportsTimeCapsules = false;
#else
    internal const bool IsBelowZero = false;
    internal const string GameName = "Subnautica";
    internal const bool SupportsTimeCapsules = true;
#endif

    internal static bool IsFeatureSupported(GameFeature feature)
    {
#if BELOWZERO
        return feature switch
        {
            GameFeature.SeamothTurbo => false,
            GameFeature.ExosuitSpeed => false,
            GameFeature.ExosuitSonar => false,
            _ => true,
        };
#else
        return true;
#endif
    }

    internal static bool ShouldPatch(Type type)
    {
#if BELOWZERO
        var name = type.FullName ?? string.Empty;
        if (name.StartsWith("InferiusQoL.Features.SeamothTurbo.", StringComparison.Ordinal)
            || name.StartsWith("InferiusQoL.Features.ExosuitSonar.", StringComparison.Ordinal))
        {
            return false;
        }

        // The BZ Prawn exists, but the current speed items clone an obsolete
        // SN1 module. Keep the separate Jump Jet MK2 patches enabled.
        if (name == "InferiusQoL.Features.ExosuitSpeed.ExosuitSpeedPatch")
            return false;
#endif
        return true;
    }

    internal static void LogTargetAndGuards(InferiusConfig cfg)
    {
        QoLLog.Info(Category.Core, $"Game target: {GameName}");
#if BELOWZERO
        var ignored = new List<string>();
        if (cfg.SeamothTurboEnabled) ignored.Add("Seamoth Turbo");
        if (cfg.ExosuitSpeedEnabled) ignored.Add("Prawn speed modules");
        if (cfg.ExosuitSonarEnabled) ignored.Add("Prawn sonar module");

        if (ignored.Count > 0)
        {
            QoLLog.Warning(Category.Core,
                "Below Zero guards disabled unsupported features: " + string.Join(", ", ignored));
        }
#endif
    }
}
