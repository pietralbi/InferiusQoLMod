namespace InferiusQoL.Features.ExosuitSpeed;

using HarmonyLib;
using InferiusQoL.Config;
using InferiusQoL.Logging;
using UnityEngine;

/// <summary>
/// Passive Prawn Suit speed boost. Installed module bonuses stack additively.
/// </summary>
[HarmonyPatch(typeof(Exosuit))]
public static class ExosuitSpeedPatch
{
    [HarmonyPostfix]
    [HarmonyPatch(nameof(Exosuit.Update))]
    public static void UpdatePostfix(Exosuit __instance)
    {
        if (__instance == null) return;

        var controller = __instance.GetComponent<ExosuitSpeedController>();
        if (controller == null)
            controller = __instance.gameObject.AddComponent<ExosuitSpeedController>();

        var cfg = InferiusConfig.Instance;
        var stats = cfg.ExosuitSpeedEnabled
            ? ExosuitSpeedItems.GetModuleStats(__instance, cfg)
            : (speedMultiplier: 1f, energyMultiplier: 1f);
        controller.SetStats(stats.speedMultiplier, stats.energyMultiplier);
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(Exosuit.FixedUpdate))]
    public static void FixedUpdatePostfix(Exosuit __instance)
    {
        if (__instance == null) return;

        var cfg = InferiusConfig.Instance;
        if (!cfg.ExosuitSpeedEnabled) return;

        float multiplier = ExosuitSpeedItems.GetModuleStats(__instance, cfg).speedMultiplier;
        float bonus = multiplier - 1f;
        if (bonus <= 0f || !__instance.jetsActive || __instance.thrustPower <= 0f) return;

        var rb = __instance.useRigidbody;
        if (rb == null) return;

        float thrustScale = 0.8f + __instance.thrustPower * 0.2f;
        float fallingScale = Mathf.Clamp01(Mathf.Max(0f, -rb.velocity.y) / 6f) + 1f;
        float baseJetForce = ExosuitJumpJetModule.GetHoverJetForce(__instance, cfg);
        rb.AddForce(Vector3.up * baseJetForce * thrustScale * fallingScale * bonus, ForceMode.Acceleration);
    }
}

internal sealed class ExosuitSpeedController : MonoBehaviour
{
    private static float _lastLoggedMultiplier = 1f;

    private Vehicle? _vehicle;
    private float _originalForwardForce;
    private float _speedMultiplier = 1f;
    private float _energyMultiplier = 1f;

    private void Start()
    {
        _vehicle = GetComponent<Vehicle>();
        if (_vehicle != null)
            _originalForwardForce = _vehicle.forwardForce;
    }

    public void SetStats(float speedMultiplier, float energyMultiplier)
    {
        _speedMultiplier = Mathf.Max(1f, speedMultiplier);
        _energyMultiplier = Mathf.Max(1f, energyMultiplier);
    }

    private void Update()
    {
        if (_vehicle == null)
        {
            _vehicle = GetComponent<Vehicle>();
            if (_vehicle == null) return;
            _originalForwardForce = _vehicle.forwardForce;
        }

        bool piloted = Player.main != null && Player.main.currentMountedVehicle == _vehicle;
        _vehicle.forwardForce = piloted ? _originalForwardForce * _speedMultiplier : _originalForwardForce;
        if (piloted)
            ConsumeExtraEngineEnergy();

        LogActiveMultiplier();
    }

    private void OnDestroy()
    {
        if (_vehicle != null)
            _vehicle.forwardForce = _originalForwardForce;
    }

    private void LogActiveMultiplier()
    {
        if (_speedMultiplier <= 1f || Mathf.Abs(_lastLoggedMultiplier - _speedMultiplier) < 0.01f)
            return;

        _lastLoggedMultiplier = _speedMultiplier;
        QoLLog.Info(Category.Exosuit,
            $"Prawn Suit speed modules active: {_speedMultiplier:0.00}x forward/jump force, {_energyMultiplier:0.00}x engine drain");
    }

    private void ConsumeExtraEngineEnergy()
    {
        if (_vehicle == null || _energyMultiplier <= 1f) return;

        var exosuit = _vehicle as Exosuit;
        if (exosuit == null) return;

        Vector3 move = AvatarInputHandler.main != null && AvatarInputHandler.main.IsEnabled()
            ? GameInput.GetMoveDirection()
            : Vector3.zero;
        bool movingOrJetting = exosuit.jetsActive || Mathf.Abs(move.x) > 0.01f || Mathf.Abs(move.z) > 0.01f;
        if (!movingOrJetting) return;

        float extraCost = (1f / 12f) * Time.deltaTime * (_energyMultiplier - 1f);
        if (extraCost > 0f)
            _vehicle.ConsumeEngineEnergy(extraCost);
    }
}
