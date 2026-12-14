namespace BlipOptimization {
    using System;
    using System.Reflection;
    using UnityEngine;
    using InferiusQoL.Features.ScannerRoom;

    public static class Tests {
        private static readonly Type Feature = typeof(DynamicScannerBlipsFeature);
        private static MethodInfo Patch(string name) => Feature.GetNestedType(name, BindingFlags.NonPublic).GetMethod("Postfix", BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly Action<uGUI_ResourceTracker> Style = (Action<uGUI_ResourceTracker>)Patch("UpdateBlipsPatch").CreateDelegate(typeof(Action<uGUI_ResourceTracker>));
        private static readonly Action<uGUI_ResourceTracker> Destroy = (Action<uGUI_ResourceTracker>)Patch("TrackerDestroyedPatch").CreateDelegate(typeof(Action<uGUI_ResourceTracker>));
        private static readonly Action NotifyLanguageChanged = (Action)Patch("LanguageChangedPatch").CreateDelegate(typeof(Action));
        private static void Check(bool pass, string message) { if (!pass) throw new Exception(message); }
        private static void Near(float actual, float expected, string message) => Check(Math.Abs(actual - expected) < .0001f, message);
        private static void Settings(bool distance = true, float range = 100, float farAlpha = .7f) {
            var settings = new BlipSettings { reading = true };
            settings.values["Graphics/BlipsMinScale"] = .2f;
            settings.values["Graphics/BlipsMaxRange"] = range;
            settings.values["Graphics/BlipsAlpha"] = farAlpha;
            settings.values["Graphics/BlipsShowDistance"] = distance;
            Patch("SerializeGraphicsSettingsPatch").Invoke(null, new object[] { settings });
        }
        public static string Run() {
            Settings();
            Language.main = new Language();
            MainCamera.camera = new Camera();
            var tracker = new uGUI_ResourceTracker();
            var node = new ResourceTrackerDatabase.ResourceInfo { techType = TechType.Titanium, position = new Vector3(0, 0, 50) };
            var blip = new uGUI_ResourceTracker.Blip(); tracker.nodes.Add(node); tracker.blips.Add(blip);
            Style(tracker);
            Check(blip.text.value == "Titanium\r\n50m" && blip.text.SetTextCalls == 1, "initial label");
            Check(blip.gameObject.ComponentLookups == 1, "initial renderer lookup");
            int lookups = Language.main.Lookups;
            for (int i = 0; i < 1000; i++) Style(tracker);
            Check(blip.gameObject.ComponentLookups == 1 && blip.text.SetTextCalls == 1, "no repeated renderer lookups/text writes");
            Check(Language.main.Lookups == lookups, "no repeated localization lookups");
            node.position.z = 50.1f; Style(tracker);
            Check(blip.text.SetTextCalls == 1, "same rounded distance reuses text");
            Near(blip.rect.localScale.x, .5992f, "unrounded size still updates smoothly");
            node.position.z = 50.5f; Style(tracker);
            Check(blip.text.SetTextCalls == 1, "Unity tie-to-even rounding preserved");
            node.position.z = 50.6f; Style(tracker);
            Check(blip.text.value == "Titanium\r\n51m" && blip.text.SetTextCalls == 2, "rounded-distance change");

            // Vanilla may assign a new resource name or reorder/reuse a pooled slot.
            node.techType = TechType.Copper; blip.text.text = "Copper"; Style(tracker);
            Check(blip.text.value == "Copper\r\n51m", "new resource gets its distance label");
            blip.text.text = "overwritten by another HUD patch"; int writes = blip.text.SetTextCalls; Style(tracker);
            Check(blip.text.value == "Copper\r\n51m" && blip.text.SetTextCalls == writes + 1, "external text overwrite restored from cache");
            node.techType = TechType.Titanium;
            Language.main.CurrentLanguage = "Czech"; Language.main.Titanium = "Titan"; Language.main.MeterSuffix = " metru";
            Style(tracker); Check(blip.text.value == "Titan\r\n51 metru", "language switch invalidates name and suffix");
            Language.main.Titanium = "New translation"; NotifyLanguageChanged(); Style(tracker);
            Check(blip.text.value == "New translation\r\n51 metru", "same-language reload notification invalidates labels");
            Language.main = new Language(); Style(tracker);
            Check(blip.text.value == "Titanium\r\n51m", "language object replacement invalidates labels");

            Settings(false); Style(tracker); Check(blip.text.value == "Titanium", "distance hidden");
            writes = blip.text.SetTextCalls;
            node.position.z = 52.6f; Style(tracker); Check(blip.text.SetTextCalls == writes, "distance-free label not rebuilt while moving");
            Settings(); Style(tracker); Check(blip.text.value == "Titanium\r\n53m", "distance restored at current value");
            node.position.z = 100; Style(tracker); Near(blip.text.alpha, 0, "threshold hides label"); Near(blip.gameObject.renderer.alpha, .7f, "threshold far alpha");
            writes = blip.text.SetTextCalls;
            node.position.z = 150; Style(tracker); Check(blip.text.SetTextCalls == writes, "far hidden labels are not rebuilt");
            Settings(true, 100, .4f); Style(tracker); Near(blip.gameObject.renderer.alpha, .4f, "opacity option applied without cache reset");
            node.techType = TechType.Copper; blip.text.text = "Copper"; Style(tracker);
            Check(blip.text.text == "Copper" && blip.text.alpha == 0, "far resource stays hidden without text rewrite");
            node.techType = TechType.Titanium; blip.text.text = "Titanium";
            node.position.z = 53; Style(tracker); Near(blip.text.alpha, 1, "near label alpha restored"); Near(blip.gameObject.renderer.alpha, 1, "near icon alpha restored");
            Check(blip.text.value == "Titanium\r\n53m", "near pooled text remains correct");
            Settings(true, 50); Style(tracker); Near(blip.text.alpha, 0, "changed threshold hides text");
            Settings(true, 200); Style(tracker); Near(blip.text.alpha, 1, "changed threshold reveals text");

            // A pool entry or text component can itself be replaced by another mod.
            var replacement = new uGUI_ResourceTracker.Blip(); tracker.blips[0] = replacement; Style(tracker);
            Check(replacement.gameObject.ComponentLookups == 1 && replacement.text.value == "Titanium\r\n53m", "replaced pool entry recached");
            replacement.text = new TMPro.TextMeshProUGUI(); Style(tracker);
            Check(replacement.text.value == "Titanium\r\n53m", "replaced text component recached");
            int componentLookups = replacement.gameObject.ComponentLookups;
            Destroy(tracker); Style(tracker);
            Check(replacement.gameObject.ComponentLookups == componentLookups + 1, "tracker destruction releases renderer cache");
            var freshTracker = new uGUI_ResourceTracker(); freshTracker.nodes.Add(node); freshTracker.blips.Add(replacement);
            componentLookups = replacement.gameObject.ComponentLookups; Style(freshTracker);
            Check(replacement.gameObject.ComponentLookups == componentLookups + 1, "separate trackers have independent caches");
            Destroy(freshTracker);
            // Transitions with no main camera/language must leave existing HUD
            // content intact and recover once the scene has initialized again.
            var savedCamera = MainCamera.camera; MainCamera.camera = null; Style(tracker); MainCamera.camera = savedCamera;
            var savedLanguage = Language.main; Language.main = null; Style(tracker); Language.main = savedLanguage;
            Style(tracker); Check(replacement.text.value == "Titanium\r\n53m", "scene initialization recovers");
            Settings();

            // Benchmark the actual postfix via a delegate: reflection's argument
            // arrays would hide allocations made by the production hot path.
            var bench = new uGUI_ResourceTracker();
            for (int i = 0; i < 100; i++) {
                bench.nodes.Add(new ResourceTrackerDatabase.ResourceInfo { position = new Vector3(0, 0, 1 + i % 90) });
                bench.blips.Add(new uGUI_ResourceTracker.Blip());
            }
            for (int i = 0; i < 100; i++) Style(bench);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) Style(bench);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Check(allocated == 0, "stable warmed styling allocated " + allocated + " bytes");
            foreach (var item in bench.blips)
                Check(item.gameObject.ComponentLookups == 1 && item.text.SetTextCalls == 1, "100,000 stable blip updates reuse renderer/text");
            Destroy(bench);
            return "PASS: renderer/text caching, smooth scale, rounding, pooling, language changes, options, overwrite recovery, lifecycle; 100,000 warmed blip updates allocate zero bytes";
        }

        public static string Benchmark() {
            Settings(); Language.main = new Language();
            var tracker = new uGUI_ResourceTracker();
            for (int i = 0; i < 100; i++) { tracker.nodes.Add(new ResourceTrackerDatabase.ResourceInfo { position = new Vector3(0, 0, 1 + i % 90) }); tracker.blips.Add(new uGUI_ResourceTracker.Blip()); }
            for (int i = 0; i < 100; i++) { OriginalStyle(tracker); Style(tracker); }
            var watch = new System.Diagnostics.Stopwatch();
            long before = GC.GetAllocatedBytesForCurrentThread(); watch.Start();
            for (int i = 0; i < 1000; i++) OriginalStyle(tracker);
            watch.Stop(); long oldBytes = GC.GetAllocatedBytesForCurrentThread() - before; double oldMs = watch.Elapsed.TotalMilliseconds;
            before = GC.GetAllocatedBytesForCurrentThread(); watch.Restart();
            for (int i = 0; i < 1000; i++) Style(tracker);
            watch.Stop(); long newBytes = GC.GetAllocatedBytesForCurrentThread() - before; double newMs = watch.Elapsed.TotalMilliseconds;
            Check(newBytes == 0 && oldBytes > 0, "stable label allocation regression");
            Destroy(tracker);
            return string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "Stable-label microbenchmark (100 blips, 1000 frames): original {0:F1} ms / {1:N0} bytes; optimized {2:F1} ms / {3:N0} bytes. Host substitutes, not Unity FPS.", oldMs, oldBytes, newMs, newBytes);
        }

        // Original styling loop retained as the reference for the microbenchmark.
        private static void OriginalStyle(uGUI_ResourceTracker tracker) {
            int index = 0;
            foreach (var node in tracker.nodes) {
                if (!(Vector3.Dot(node.position - MainCamera.camera.transform.position, MainCamera.camera.transform.forward) > 0)) continue;
                float distance = Vector3.Distance(node.position, MainCamera.camera.transform.position);
                var blip = tracker.blips[index++];
                blip.rect.localScale = Vector3.one * ((-1f + .2f) * (Math.Min(distance, 100) / 100) + 1f);
                if (distance >= 100) { blip.text.SetAlpha(0); blip.gameObject.GetComponent<CanvasRenderer>().SetAlpha(.7f); }
                else {
                    blip.text.SetAlpha(1);
                    blip.text.SetText(Language.main.Get(node.techType.AsString(false)) + "\r\n" + Mathf.RoundToInt(distance) + Language.main.Get("MeterSuffix"), true);
                    blip.gameObject.GetComponent<CanvasRenderer>().SetAlpha(1);
                }
            }
        }
    }
}
