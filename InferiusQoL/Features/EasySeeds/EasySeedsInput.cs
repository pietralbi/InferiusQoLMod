namespace InferiusQoL.Features.EasySeeds;

using System;
using System.Reflection;
using InferiusQoL.Logging;
using Nautilus.Handlers;
#if SUBNAUTICA
using UnityEngine.InputSystem;
#else
using InferiusQoL.Config;
using UnityEngine;
#endif

internal static class EasySeedsInput
{
    private const string ButtonId = "InferiusQoLHarvestSeeds";
    private const string InputCategory = "Inferius Quality of Life";
    private const string Language = "English";

    private static bool _registered;

    internal static GameInput.Button HarvestSeeds { get; private set; } = GameInput.Button.None;

    internal static bool IsAvailable
    {
        get
        {
#if BELOWZERO
            return _registered;
#else
            return HarvestSeeds != GameInput.Button.None;
#endif
        }
    }

    internal static void Register()
    {
        if (_registered)
            return;

        try
        {
#if BELOWZERO
            // Below Zero exposes mod keybinds in each mod's own options panel.
            // InferiusConfig is already registered with Nautilus, so its Keybind
            // field is the native BZ registration path.
            HarvestSeeds = GameInput.Button.None;
#else
            var builder = EnumHandler.AddEntry<GameInput.Button>(ButtonId, Assembly.GetExecutingAssembly());
            if (builder == null)
            {
                HarvestSeeds = (GameInput.Button)Enum.Parse(typeof(GameInput.Button), ButtonId);
            }
            else
            {
                HarvestSeeds = builder
                    .CreateInput(string.Empty, string.Empty, Language, InputActionType.Button)
                    .WithKeyboardBinding("<Mouse>/leftButton", string.Empty)
                    .WithCategory(InputCategory)
                    .SetBindable(GameInput.Device.Keyboard)
                    .AvoidConflicts(GameInput.Device.Keyboard)
                    .Value;
            }
#endif

            _registered = true;
            QoLLog.Info(Category.EasySeeds, $"Registered Easy Seeds input as {HarvestSeeds}");
        }
        catch (Exception ex)
        {
            HarvestSeeds = GameInput.Button.None;
            QoLLog.Error(Category.EasySeeds, "Failed to register Easy Seeds input", ex);
        }
    }

    internal static bool GetButtonDown()
    {
#if BELOWZERO
        return Input.GetKeyDown(InferiusConfig.Instance.EasySeedsHarvestKey);
#else
        return GameInput.GetButtonDown(HarvestSeeds);
#endif
    }

    internal static string FormatBinding()
    {
#if BELOWZERO
        return InferiusConfig.Instance.EasySeedsHarvestKey.ToString();
#else
        return InputCompatibility.FormatButton(HarvestSeeds, false);
#endif
    }
}
