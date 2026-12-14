#if BELOWZERO
namespace InferiusQoL.Features.StasisRifle;

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using InferiusQoL.Assets;
using InferiusQoL.Logging;
using UnityEngine;

internal static class StasisRifleAnimations
{
    private const string ControllerName = "InferiusStasisRiflePlayerController";
    private static AssetBundle? _bundle;
    private static RuntimeAnimatorController? _controller;
    private static Texture2D? _illumination;
    private static bool _attempted;

    private static bool LoadAssets()
    {
        if (_controller != null) return true;
        if (_attempted) return false;
        _attempted = true;
        try
        {
            var directory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            _bundle = AssetBundle.LoadFromFile(Path.Combine(directory!, "Assets", "StasisRifleAnimations.bundle"));
            if (_bundle == null) throw new InvalidOperationException("Animation bundle could not be loaded");
            var controller = _bundle.LoadAsset<RuntimeAnimatorController>(
                "assets/inferiusstasisrifleplayercontroller.controller");
            if (controller == null) throw new InvalidOperationException("Restored player controller is missing");
            var names = new HashSet<string>();
            foreach (var clip in controller.animationClips)
                if (clip != null) names.Add(clip.name);
            foreach (var name in new[] { "stasus gun fire", "stasus gun idle", "stasus gun deploy",
                "stasus gun bash", "stasus gun charging", "First_use_anim", "stasus gun reload", "Stasis_rifle_unequip" })
                if (!names.Contains(name)) throw new InvalidOperationException("Missing original rifle clip: " + name);
            _illumination = IconLoader.LoadTextureFromAssets("StasisRifleIllum.png");
            _controller = controller;
            QoLLog.Info(Category.Core, "Loaded all eight original Subnautica Stasis Rifle arm animations.");
            return true;
        }
        catch (Exception ex)
        {
            QoLLog.Error(Category.Core, "Could not restore Stasis Rifle animations", ex);
            return false;
        }
    }

    internal static void Install(ArmsController arms)
    {
        if (arms == null) return;
        var animator = arms.GetComponent<Animator>();
        if (animator == null || animator.runtimeAnimatorController == null) return;
        if (animator.runtimeAnimatorController.name == ControllerName) return;
        // BZ's own controller with only the eight empty stasis motions restored.
        // Retain Robin's avatar, bones and all other BZ state machines.
        if (!LoadAssets()) return;
        animator.runtimeAnimatorController = _controller;
    }

    private static void RestoreMaterial(global::StasisRifle rifle)
    {
        // BZ removed this texture while retaining MARMO_EMISSION. A missing mask
        // turns the entire rifle into a white light instead of small strips.
        if (_illumination == null && !LoadAssets()) return;
        if (_illumination == null) return;
        foreach (var renderer in rifle.GetComponentsInChildren<Renderer>(true))
            foreach (var material in renderer.materials)
                if (material != null && material.name.StartsWith("stasis_rifle", StringComparison.Ordinal)
                    && material.HasProperty("_Illum"))
                    material.SetTexture("_Illum", _illumination);
    }

    [HarmonyPatch(typeof(ArmsController), "Start")]
    private static class ArmsStartPatch
    {
        private static void Postfix(ArmsController __instance)
        {
            if (StasisRifleFeature.Registered) Install(__instance);
        }
    }

    [HarmonyPatch(typeof(PlayerTool), nameof(PlayerTool.OnDraw))]
    private static class DrawPatch
    {
        private static void Prefix(PlayerTool __instance)
        {
            if (__instance is not global::StasisRifle rifle) return;
            if (Player.main != null) Install(Player.main.armsController);
            RestoreMaterial(rifle);
        }
    }
}
#endif
