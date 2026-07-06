namespace InferiusQoL.Features.EasySeeds;

using System;
using System.Reflection;
using InferiusQoL.Logging;
using Nautilus.Handlers;
using UnityEngine.InputSystem;

internal static class EasySeedsInput
{
    private const string ButtonId = "InferiusQoLHarvestSeeds";
    private const string InputCategory = "Inferius Quality of Life";
    private const string Language = "English";

    private static bool _registered;

    internal static GameInput.Button HarvestSeeds { get; private set; } = GameInput.Button.None;

    internal static void Register()
    {
        if (_registered)
            return;

        try
        {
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

            _registered = true;
            QoLLog.Info(Category.EasySeeds, $"Registered Easy Seeds input as {HarvestSeeds}");
        }
        catch (Exception ex)
        {
            HarvestSeeds = GameInput.Button.None;
            QoLLog.Error(Category.EasySeeds, "Failed to register Easy Seeds input", ex);
        }
    }
}
