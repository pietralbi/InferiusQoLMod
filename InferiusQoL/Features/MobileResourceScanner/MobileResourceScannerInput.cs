namespace InferiusQoL.Features.MobileResourceScanner;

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

internal static class MobileResourceScannerInput
{
    private const string ButtonId = "InferiusQoLOpenMobileResourceScanner";
    private const string InputCategory = "Inferius Quality of Life";
    private const string Language = "English";

    private static bool _registered;

    internal static GameInput.Button OpenMenu { get; private set; } = GameInput.Button.None;

    internal static bool IsAvailable
    {
        get
        {
#if BELOWZERO
            return _registered;
#else
            return OpenMenu != GameInput.Button.None;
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
            OpenMenu = GameInput.Button.None;
#else
            var builder = EnumHandler.AddEntry<GameInput.Button>(ButtonId, Assembly.GetExecutingAssembly());
            if (builder == null)
            {
                OpenMenu = (GameInput.Button)Enum.Parse(typeof(GameInput.Button), ButtonId);
            }
            else
            {
                OpenMenu = builder
                    .CreateInput(string.Empty, string.Empty, Language, InputActionType.Button)
                    .WithKeyboardBinding("<Keyboard>/q", string.Empty)
                    .WithCategory(InputCategory)
                    .SetBindable(GameInput.Device.Keyboard)
                    .AvoidConflicts(GameInput.Device.Keyboard)
                    .Value;
            }
#endif

            _registered = true;
            QoLLog.Info(Category.MobileScanner, $"Registered Mobile Resource Scanner input as {OpenMenu}");
        }
        catch (Exception ex)
        {
            OpenMenu = GameInput.Button.None;
            QoLLog.Error(Category.MobileScanner, "Failed to register Mobile Resource Scanner input", ex);
        }
    }

    internal static bool GetButtonDown()
    {
#if BELOWZERO
        return Input.GetKeyDown(InferiusConfig.Instance.MobileResourceScannerMenuKey);
#else
        return GameInput.GetButtonDown(OpenMenu);
#endif
    }

    internal static string FormatBinding()
    {
#if BELOWZERO
        return InferiusConfig.Instance.MobileResourceScannerMenuKey.ToString();
#else
        return InputCompatibility.FormatButton(OpenMenu);
#endif
    }
}
