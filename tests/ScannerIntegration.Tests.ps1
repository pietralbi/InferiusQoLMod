param([switch]$BelowZero)
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '../InferiusQoL/Features'
$feature = Get-Content (Join-Path $root 'MobileResourceScanner/MobileResourceScannerFeature.cs') -Raw

# Compile the real scanning/energy/source methods, tracker hooks, tracker state
# and Dynamic Blips together. Only Unity, input eligibility and world data are
# substituted. Keep the large unrelated menu/crafting UI out of this harness.
function Get-MethodSource([string]$signature) {
    $start = $feature.IndexOf($signature, [StringComparison]::Ordinal)
    if ($start -lt 0) { throw "Missing production method: $signature" }
    $brace = $feature.IndexOf('{', $start)
    $depth = 1
    $end = $brace + 1
    while ($depth -gt 0 -and $end -lt $feature.Length) {
        if ($feature[$end] -eq '{') { $depth++ }
        elseif ($feature[$end] -eq '}') { $depth-- }
        $end++
    }
    if ($depth -ne 0) { throw "Unbalanced production method: $signature" }
    $feature.Substring($start, $end - $start)
}
$methods = @(
    'private static int ResolveMobileSource()',
    'internal static MobileScannerTrackerState GetTrackerState(',
    'internal static int GetScannerCountFallback(',
    'internal static void GatherMobileNodes(',
    'private static void SetCurrentResource(ScannerSource',
    'private static bool TryConsumeScannerEnergy(',
    'private static bool TryConsumeVehicleEnergy(',
    'private static float GetScanEnergyAmount(',
    'private static int GetRangeMeters(',
    'private static int GetIntervalSeconds(',
    'private static TechType GetCurrentTechType(',
    'internal static void OnTrackerDestroyed('
) | ForEach-Object { Get-MethodSource $_ }
if (!$BelowZero) { $methods += Get-MethodSource 'private static class ResourceTrackerIsVisibleNowPatch' }
$core = "namespace InferiusQoL.Features.MobileResourceScanner { using System; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Reflection.Emit; using HarmonyLib; using InferiusQoL.Localization; internal static partial class MobileResourceScannerFeature {`n" + ($methods -join "`n") + "`n} }"
$sources = @((Get-Content (Join-Path $PSScriptRoot 'ScannerTestStubs.cs') -Raw), (Get-Content (Join-Path $PSScriptRoot 'ScannerIntegrationHarness.cs') -Raw), $core)
foreach ($path in @('MobileResourceScanner/MobileScannerTrackerState.cs', 'MobileResourceScanner/MobileScannerTrackerPatches.cs', 'ScannerRoom/DynamicScannerBlipsFeature.cs')) {
    $source = Get-Content (Join-Path $root $path) -Raw
    $source = [regex]::Replace($source, 'namespace ([\w.]+);', 'namespace $1 {') + "`n}"
    $sources += $source
}
[string[]]$compilerOptions = if ($BelowZero) { @('/define:BELOWZERO') } else { @('/define:SUBNAUTICA') }
$compilerOptions += '/nowarn:8632,0649,0169,0414'
Add-Type -TypeDefinition ($sources -join "`n") -CompilerOptions $compilerOptions
[ScannerIntegrationTests]::Run()
[ScannerIntegrationTests]::Benchmark()
[ScannerIntegrationTests]::Benchmark($true)
