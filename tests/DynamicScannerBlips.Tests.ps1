# Run with pwsh -File tests/DynamicScannerBlips.Tests.ps1. Exercises the actual
# port with lightweight game/UI substitutes; no running Unity player needed.
param([switch]$BelowZero)
$ErrorActionPreference = 'Stop'
$source = Get-Content (Join-Path $PSScriptRoot '../InferiusQoL/Features/ScannerRoom/DynamicScannerBlipsFeature.cs') -Raw
$source = $source.Replace('namespace InferiusQoL.Features.ScannerRoom;', 'namespace InferiusQoL.Features.ScannerRoom {') + "`n}"
$stubs = @'
public static class BlipTests {
    static Type Feature => typeof(InferiusQoL.Features.ScannerRoom.DynamicScannerBlipsFeature);
    static object Call(string patch, string method, params object[] args) => Feature.GetNestedType(patch, BindingFlags.NonPublic).GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
    static void Check(bool pass, string message) { if (!pass) throw new Exception(message); }
    static void Near(float actual, float expected, string message) => Check(Math.Abs(actual - expected) < .0001f, message);
    public static string Run() {
        InferiusQoL.Features.ScannerRoom.DynamicScannerBlipsFeature.Init();
        Check((bool)Call("UpdateBlipsPatch", "Prepare"), "enabled by default");
        var ui = new uGUI_OptionsPanel(); Call("GraphicsOptionsPatch", "Postfix", ui);
        Near(ui.sliders[0][0], 20, "initial minimum size"); Near(ui.sliders[1][0], 100, "initial threshold");
        Near(ui.sliders[2][0], 70, "initial opacity"); Near(ui.sliders[2][3], 50, "original opacity reset");
        Check(ui.distance, "distance enabled initially");
        var settings = new BlipSettings(); Call("SerializeGraphicsSettingsPatch", "Postfix", settings);
        Check(settings.values.Count == 4 && settings.values.ContainsKey("Graphics/BlipsShowDistance"), "original settings keys");
        var tracker = new uGUI_ResourceTracker();
        // Insert a node behind the camera first: it must not consume a blip index.
        tracker.nodes.Add(new uGUI_ResourceTracker.Node { position = new Vector3(0, 0, -10) });
        foreach (float distance in new[] { 0.01f, 50f, 99.9f, 100f, 200f }) {
            tracker.nodes.Add(new uGUI_ResourceTracker.Node { position = new Vector3(0, 0, distance) });
            tracker.blips.Add(new uGUI_ResourceTracker.Blip());
        }
        Call("UpdateBlipsPatch", "Postfix", tracker);
        Near(tracker.blips[0].rect.localScale.x, .99992f, "near full size");
        Near(tracker.blips[1].rect.localScale.x, .6f, "linear halfway scale");
        Near(tracker.blips[3].rect.localScale.x, .2f, "threshold minimum scale");
        Near(tracker.blips[4].rect.localScale.x, .2f, "far minimum scale");
        Check(tracker.blips[1].text.value == "Titanium\r\n50m", "localized resource plus distance");
        Near(tracker.blips[2].text.alpha, 1, "label just inside threshold");
        Near(tracker.blips[3].text.alpha, 0, "label hidden exactly at threshold");
        Near(tracker.blips[4].gameObject.renderer.alpha, .7f, "far icon opacity");
        settings.values["Graphics/BlipsShowDistance"] = false; settings.reading = true;
        Call("SerializeGraphicsSettingsPatch", "Postfix", settings); Call("UpdateBlipsPatch", "Postfix", tracker);
        Check(tracker.blips[1].text.value == "Titanium", "distance toggle");
        // Reuse a formerly distant pooled blip for a near target.
        tracker.nodes.Clear(); tracker.nodes.Add(new uGUI_ResourceTracker.Node { position = new Vector3(0, 0, 50) });
        tracker.blips[0] = tracker.blips[4]; Call("UpdateBlipsPatch", "Postfix", tracker);
        Near(tracker.blips[0].text.alpha, 1, "pooled label restored"); Near(tracker.blips[0].gameObject.renderer.alpha, 1, "pooled opacity restored");
        tracker.visible = tracker.showGUI = false; tracker.blips[0].text.value = "unchanged";
        Call("UpdateBlipsPatch", "Postfix", tracker); Check(tracker.blips[0].text.value == "unchanged", "invisible HUD skipped");
        InferiusQoL.Config.InferiusConfig.Instance.DynamicScannerBlipsEnabled = false;
        InferiusQoL.Features.ScannerRoom.DynamicScannerBlipsFeature.Init(); Check(!(bool)Call("UpdateBlipsPatch", "Prepare"), "disabled feature skipped");
        InferiusQoL.Config.InferiusConfig.Instance.DynamicScannerBlipsEnabled = true;
        BepInEx.Bootstrap.Chainloader.PluginInfos.Add("com.whotnt.subnautica.dynamicscannerblips.mod", new object());
        InferiusQoL.Features.ScannerRoom.DynamicScannerBlipsFeature.Init();
        foreach (string patch in new[] { "UpdateBlipsPatch", "GraphicsOptionsPatch", "CaptureGraphicsTabPatch", "SerializeGraphicsSettingsPatch", "LanguageChangedPatch", "TrackerDestroyedPatch" })
            Check(!(bool)Call(patch, "Prepare"), "standalone owns " + patch);
        return "PASS: defaults, Graphics controls, serialization, distance/threshold behavior, pooled blips, visibility and standalone ownership";
    }
}
'@
[string[]]$compilerOptions = if ($BelowZero) { @('/define:BELOWZERO') } else { @('/define:SUBNAUTICA') }
$compilerOptions += '/nowarn:8632'
$stubs = (Get-Content (Join-Path $PSScriptRoot 'ScannerTestStubs.cs') -Raw) + "`n" + $stubs
$stubs += "`n" + (Get-Content (Join-Path $PSScriptRoot 'BlipOptimizationHarness.cs') -Raw)
Add-Type -TypeDefinition ($stubs + "`n" + $source) -CompilerOptions $compilerOptions
[BlipTests]::Run()
[BlipOptimization.Tests]::Run()
[BlipOptimization.Tests]::Benchmark()

