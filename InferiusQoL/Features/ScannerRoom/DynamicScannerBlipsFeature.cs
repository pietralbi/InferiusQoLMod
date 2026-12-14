namespace InferiusQoL.Features.ScannerRoom;

using InferiusQoL.Localization;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BepInEx.Bootstrap;
using HarmonyLib;
using InferiusQoL.Config;
using UnityEngine;
using ISerializer = GameSettings.ISerializer;

// Port of Dynamic Scanner Blips 1.1.2. Keep the original Graphics settings and
// serialization keys so existing settings survive removal of the standalone DLL.
internal static class DynamicScannerBlipsFeature
{
    internal const string StandalonePluginId = "com.whotnt.subnautica.dynamicscannerblips.mod";
    internal static bool External => Chainloader.PluginInfos.ContainsKey(StandalonePluginId);
    internal static bool Active { get; private set; }

    private static float minScale = 0.2f;
    private static float maxRange = 100f;
    private static float distantAlpha = 0.7f;
    private static bool showDistance = true;
    private static int graphicsTabIndex;
    private static int languageRevision;
    private static readonly ConditionalWeakTable<uGUI_ResourceTracker, TrackerCache> Caches = new();

    private sealed class TrackerCache
    {
        internal readonly List<BlipCache> Blips = new();
        internal readonly Dictionary<TechType, string> Names = new();
        internal Language? Language;
        internal string? LanguageName;
        internal string MeterSuffix = string.Empty;
        internal int Revision = -1;

        internal void UpdateLanguage(Language language)
        {
            var name = language.GetCurrentLanguage();
            if (ReferenceEquals(Language, language) && LanguageName == name && Revision == languageRevision)
                return;
            Language = language;
            LanguageName = name;
            Revision = languageRevision;
            Names.Clear();
            MeterSuffix = language.Get("MeterSuffix");
            foreach (var blip in Blips) blip.LabelValid = false;
        }

        internal string GetName(TechType type)
        {
            if (!Names.TryGetValue(type, out var name))
                Names.Add(type, name = Language!.Get(type.AsString(false)));
            return name;
        }
    }

    private sealed class BlipCache
    {
        internal readonly GameObject GameObject;
        internal readonly TMPro.TextMeshProUGUI Text;
        internal CanvasRenderer? Renderer;
        internal bool LabelValid;
        internal TechType TechType;
        internal int RoundedDistance;
        internal bool ShowDistance;
        internal string DisplayText = string.Empty;

        internal BlipCache(uGUI_ResourceTracker.Blip blip)
        {
            GameObject = blip.gameObject;
            Text = blip.text;
            Renderer = GameObject.GetComponent<CanvasRenderer>();
        }

        internal void UpdateLabel(TrackerCache tracker, TechType type, float distance)
        {
            int rounded = showDistance ? Mathf.RoundToInt(distance) : 0;
            if (!LabelValid || TechType != type || RoundedDistance != rounded || ShowDistance != showDistance)
            {
                string name = tracker.GetName(type);
                DisplayText = showDistance ? name + "\r\n" + rounded + tracker.MeterSuffix : name;
                TechType = type;
                RoundedDistance = rounded;
                ShowDistance = showDistance;
                LabelValid = true;
            }

            // Vanilla can overwrite a pooled label when its resource changes.
            // Reapply cached content in that case, without rebuilding a string.
            if (Text.text != DisplayText) Text.SetText(DisplayText, true);
        }
    }

    internal static void Init()
    {
        Active = InferiusConfig.Instance.DynamicScannerBlipsEnabled && !External;
    }

    [HarmonyPatch(typeof(Language), nameof(Language.NotifyLanguageChanged))]
    private static class LanguageChangedPatch
    {
        private static bool Prepare() => Active;
        private static void Postfix() => languageRevision++;
    }

    [HarmonyPatch(typeof(uGUI_ResourceTracker), "OnDestroy")]
    private static class TrackerDestroyedPatch
    {
        private static bool Prepare() => Active;
        private static void Postfix(uGUI_ResourceTracker __instance) => Caches.Remove(__instance);
    }

    [HarmonyPatch(typeof(uGUI_TabbedControlsPanel), "AddTab")]
    private static class CaptureGraphicsTabPatch
    {
        private static bool Prepare() => Active;

        private static void Postfix(int __result, string label)
        {
            if (label.Equals("Graphics"))
                graphicsTabIndex = __result;
        }
    }

    [HarmonyPatch(typeof(uGUI_OptionsPanel), "AddGraphicsTab")]
    private static class GraphicsOptionsPatch
    {
        private static bool Prepare() => Active;

        private static void Postfix(uGUI_OptionsPanel __instance)
        {
            __instance.AddHeading(graphicsTabIndex, L.Get("InferiusQoL.DynamicBlips.Heading"));
            __instance.AddSliderOption(graphicsTabIndex, L.Get("InferiusQoL.DynamicBlips.MinSize"), minScale * 100f,
                10f, 70f, 20f, 10f, v => minScale = v / 100f, (SliderLabelMode)3, "F0",
                L.Get("InferiusQoL.DynamicBlips.MinSizeTooltip"));
            __instance.AddSliderOption(graphicsTabIndex, L.Get("InferiusQoL.DynamicBlips.MinDistance"), maxRange,
                50f, 200f, 100f, 10f, v => maxRange = v, (SliderLabelMode)3, "F0",
                L.Get("InferiusQoL.DynamicBlips.MinDistanceTooltip"));
            // The original starts at 70% but its slider reset value is 50%.
            __instance.AddSliderOption(graphicsTabIndex, L.Get("InferiusQoL.DynamicBlips.Opacity"), distantAlpha * 100f,
                10f, 100f, 50f, 10f, v => distantAlpha = v / 100f, (SliderLabelMode)3, "F0",
                L.Get("InferiusQoL.DynamicBlips.OpacityTooltip"));
            __instance.AddToggleOption(graphicsTabIndex, L.Get("InferiusQoL.DynamicBlips.ShowDistance"), showDistance,
                v => showDistance = v, L.Get("InferiusQoL.DynamicBlips.ShowDistanceTooltip"));
        }
    }

    [HarmonyPatch(typeof(uGUI_ResourceTracker), "UpdateBlips")]
    private static class UpdateBlipsPatch
    {
        private static bool Prepare() => Active;

        private static void Postfix(uGUI_ResourceTracker __instance)
        {
#if BELOWZERO
            if (!__instance.showGUI)
#else
            if (!__instance.visible)
#endif
                return;

            var camera = MainCamera.camera;
            var language = Language.main;
            if (camera == null || language == null) return;
            var position = camera.transform.position;
            var forward = camera.transform.forward;
            var cache = Caches.GetValue(__instance, _ => new TrackerCache());
            cache.UpdateLanguage(language);
            int index = 0;
            foreach (var node in __instance.nodes)
            {
                if (!(Vector3.Dot(node.position - position, forward) > 0f))
                    continue;

                if (index >= __instance.blips.Count) return;
                float distance = Vector3.Distance(node.position, position);
                float clampedDistance = Math.Min(distance, maxRange);
                float scale = (-1f + minScale) * (clampedDistance / maxRange) + 1f;
                var blip = __instance.blips[index];
                BlipCache appearance;
                if (index == cache.Blips.Count)
                {
                    appearance = new BlipCache(blip);
                    cache.Blips.Add(appearance);
                }
                else
                {
                    appearance = cache.Blips[index];
                    if (appearance.GameObject != blip.gameObject || appearance.Text != blip.text)
                        cache.Blips[index] = appearance = new BlipCache(blip);
                    else if (appearance.Renderer == null)
                        appearance.Renderer = blip.gameObject.GetComponent<CanvasRenderer>();
                }
                blip.rect.localScale = Vector3.one * scale;

                if (distance >= maxRange)
                {
                    if (blip.text.alpha != 0f) blip.text.SetAlpha(0f);
                    appearance.Renderer?.SetAlpha(distantAlpha);
                }
                else
                {
                    if (blip.text.alpha != 1f) blip.text.SetAlpha(1f);
                    appearance.UpdateLabel(cache, node.techType, distance);
                    appearance.Renderer?.SetAlpha(1f);
                }

                index++;
            }
        }
    }

    [HarmonyPatch(typeof(GameSettings), "SerializeGraphicsSettings")]
    private static class SerializeGraphicsSettingsPatch
    {
        private static bool Prepare() => Active;

        private static void Postfix(ISerializer serializer)
        {
            minScale = serializer.Serialize("Graphics/BlipsMinScale", minScale);
            maxRange = serializer.Serialize("Graphics/BlipsMaxRange", maxRange);
            distantAlpha = serializer.Serialize("Graphics/BlipsAlpha", distantAlpha);
            showDistance = serializer.Serialize("Graphics/BlipsShowDistance", showDistance);
        }
    }
}
