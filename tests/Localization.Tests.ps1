param([switch]$BelowZero)
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '../InferiusQoL'
$loader = Get-Content (Join-Path $root 'Localization/L.cs') -Raw
$loader = $loader.Replace('Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)', 'LocalizationTestEnvironment.Root')
$loader = $loader.Replace('using Newtonsoft.Json;', 'using ScannerLocalizationTestJson;')
$loader = [regex]::Replace($loader, 'namespace ([\w.]+);', 'namespace $1 {') + "`n}"
$stubs = @'
using System;
using System.Collections.Generic;
public static class LocalizationTestEnvironment { public static string Root; }
namespace UnityEngine { }
namespace ScannerLocalizationTestJson {
    public static class JsonConvert {
        public static Func<string, Dictionary<string, string>> Parse;
        public static T DeserializeObject<T>(string json) => (T)(object)Parse(json);
    }
}
namespace InferiusQoL.Logging {
    public enum Category { Config }
    public static class QoLLog {
        public static void Error(Category category, string text) { throw new Exception(text); }
        public static void Error(Category category, string text, Exception error) { throw new Exception(text, error); }
        public static void Warning(Category category, string text) { throw new Exception(text); }
        public static void Debug(Category category, string text) { }
        public static void Info(Category category, string text) { }
    }
}
namespace Nautilus.Handlers {
    public static class LanguageHandler {
        public static readonly Dictionary<string, Dictionary<string, string>> Lines = new Dictionary<string, Dictionary<string, string>>();
        public static void SetLanguageLine(string key, string value, string language) {
            if (!Lines.ContainsKey(language)) Lines[language] = new Dictionary<string, string>();
            Lines[language][key] = value;
        }
    }
}
public class Language {
    public static Language main = new Language();
    public string Get(string key) => key;
}
'@
$target = if ($BelowZero) { 'BELOWZERO' } else { 'SUBNAUTICA' }
Add-Type -TypeDefinition ($stubs + "`n" + $loader) -CompilerOptions @("/define:$target", '/nowarn:8632')
[LocalizationTestEnvironment]::Root = (Resolve-Path $root).Path
[ScannerLocalizationTestJson.JsonConvert]::Parse = {
    param($json)
    $values = [System.Collections.Generic.Dictionary[string,string]]::new()
    foreach ($entry in (ConvertFrom-Json -InputObject $json -AsHashtable).GetEnumerator()) { $values.Add($entry.Key, $entry.Value) }
    return ,$values
}
[InferiusQoL.Localization.L]::LoadAll()
$keys = @('InferiusMobileResourceScanner', 'Tooltip_InferiusMobileResourceScanner',
    'InferiusMobileResourceScannerVehicleModule', 'Tooltip_InferiusMobileResourceScannerVehicleModule',
    'OptionInferiusQoLOpenMobileResourceScanner', 'OptionDesc_InferiusQoLOpenMobileResourceScanner')
if ($BelowZero) { $keys += @('StasisRifle', 'Tooltip_StasisRifle') }
$feature = Get-Content (Join-Path $root 'Features/MobileResourceScanner/MobileResourceScannerFeature.cs') -Raw
$keys += [regex]::Matches($feature, 'L.Get\("([^"]+)"') | ForEach-Object { $_.Groups[1].Value }
$itemIds = [System.Collections.Generic.HashSet[string]]::new()
foreach ($file in Get-ChildItem (Join-Path $root 'Features') -Filter '*.cs' -Recurse) {
    $source = Get-Content $file.FullName -Raw
    foreach ($match in [regex]::Matches($source, '(?:const string \w*ClassId\s*=|classId:)\s*"([^"]+)"')) {
        $null = $itemIds.Add($match.Groups[1].Value)
    }
    $keys += [regex]::Matches($source, 'L.Get(?:OrFallback)?\(\s*"([^"]+)"\s*[,)]') | ForEach-Object { $_.Groups[1].Value }
    $keys += [regex]::Matches($source, '\b\w*(?:TextKey|NameKey)\s*=\s*"([^"]+)"') | ForEach-Object { $_.Groups[1].Value }
    if ($source -match '(?:GUILayout\.(?:Button|Label)|ErrorMessage\.Add(?:Error|Warning|Message)|ShowToast|StackRestoreOptionsFeedback\.Show)\(\s*\$?"[A-Za-z]') {
        throw "Hardcoded player-facing text: $($file.Name)"
    }
}
foreach ($id in $itemIds) { $keys += $id; $keys += 'Tooltip_' + $id }
$config = Get-Content (Join-Path $root 'Config/InferiusConfig.cs') -Raw
$keys += [regex]::Matches($config, '\[(?:Toggle|Slider|Choice|Keybind|Button)\("([^"]+)"') | ForEach-Object { $_.Groups[1].Value }
$keys += [regex]::Matches($config, 'Tooltip = "([^"]+)"|const string (?:RequiresReloadTooltip|ScannerRoomFeatureLabel) = "([^"]+)"') | ForEach-Object { $_.Groups[1].Value + $_.Groups[2].Value }
foreach ($choice in [regex]::Matches($config, '\[Choice\([^;]*?new\[\]\s*\{([^}]+)\}')) {
    $keys += [regex]::Matches($choice.Groups[1].Value, '"([^"]+)"') | ForEach-Object { $_.Groups[1].Value } | Where-Object { $_.Length -gt 1 }
}
$console = Get-Content (Join-Path $root 'Console/ConsoleCommands.cs') -Raw
$keys += [regex]::Matches($console, 'L.Get\("([^"]+)"\s*[,)]') | ForEach-Object { $_.Groups[1].Value }
foreach ($direction in 'N NNE NE ENE E ESE SE SSE S SSW SW WSW W WNW NW NNW'.Split(' ')) { $keys += 'InferiusQoL.Teleport.Compass.' + $direction }
$keys = $keys | Sort-Object -Unique
foreach ($language in @('English', 'Czech')) {
    $lines = [Nautilus.Handlers.LanguageHandler]::Lines[$language]
    foreach ($key in $keys) {
        if (!$lines.ContainsKey($key) -or !$lines[$key]) { throw "Missing $language translation: $key" }
    }
    # Equipment descriptions should read like native PDA entries. Current oxygen
    # and charge belong to the game's secondary tooltip, not hardcoded prose.
    $descriptionKeys = @($itemIds | ForEach-Object { 'Tooltip_' + $_ }) + @('Tooltip_ExosuitJetUpgradeModule')
    if ($BelowZero) { $descriptionKeys += 'Tooltip_StasisRifle' }
    foreach ($key in $descriptionKeys) {
        if ($lines[$key] -match '(?i)\bmod(?:s|ded)?\b|default|configur|SlotExtender|\bcraft\w*|recipe|mid-game|late-game|endgame|výchozí|nastavení|spotřebuje|recept|odemkne') {
            throw "Implementation or recipe metadata in $language item description: $key"
        }
        if ($lines[$key] -match '\d') { throw "Hardcoded stat in $language item description: $key" }
    }
    $tooltip = $lines['Tooltip_InferiusMobileResourceScannerVehicleModule']
    $vehicle = if ($BelowZero) { 'Seatruck' } else { 'Seamoth' }
    $excluded = if ($BelowZero) { 'Seamoth' } else { 'Seatruck' }
    if ($tooltip -notmatch $vehicle -or $tooltip -notmatch 'Prawn' -or $tooltip -match $excluded) { throw "Wrong $target vehicles in $language tooltip" }
    foreach ($key in @('InferiusQoL.MobileScanner.Tracking', 'InferiusQoL.MobileScanner.ResourceSet')) {
        if ([string]::Format($lines[$key], 'Copper') -notmatch 'Copper') { throw "Broken format: $key" }
    }
    $null = [string]::Format($lines['InferiusQoL.MobileScanner.RangeRefresh'], 500, 10)
}
foreach ($key in [Nautilus.Handlers.LanguageHandler]::Lines['English'].Keys) {
    $english = [Nautilus.Handlers.LanguageHandler]::Lines['English'][$key]
    $czech = [Nautilus.Handlers.LanguageHandler]::Lines['Czech'][$key]
    if (!$czech) { throw "Missing Czech translation: $key" }
    $englishArgs = [regex]::Matches($english, '\{(\d+)(?:,[^:}]+)?(?::[^}]+)?\}') | ForEach-Object { $_.Groups[1].Value } | Sort-Object
    $czechArgs = [regex]::Matches($czech, '\{(\d+)(?:,[^:}]+)?(?::[^}]+)?\}') | ForEach-Object { $_.Groups[1].Value } | Sort-Object
    if (($englishArgs -join ',') -ne ($czechArgs -join ',')) { throw "Mismatched placeholders: $key" }
    $formatArgs = [object[]]@(1, 2, 3, 4, 5, 6, 7, 8, 9, 10)
    $null = [string]::Format($english, $formatArgs)
    $null = [string]::Format($czech, $formatArgs)
}
# Nautilus registers English fallback names/tooltips after LoadAll. The final
# ApplyAll must restore file translations, including the selected game override.
$nameKey = 'InferiusMobileResourceScannerVehicleModule'
$tooltipKey = 'Tooltip_' + $nameKey
$expectedName = [Nautilus.Handlers.LanguageHandler]::Lines['English'][$nameKey]
$expectedTooltip = [Nautilus.Handlers.LanguageHandler]::Lines['English'][$tooltipKey]
[Nautilus.Handlers.LanguageHandler]::SetLanguageLine($nameKey, 'Registration fallback name', 'English')
[Nautilus.Handlers.LanguageHandler]::SetLanguageLine($tooltipKey, 'Registration fallback tooltip', 'English')
[InferiusQoL.Localization.L].GetMethod('ApplyAll', [Reflection.BindingFlags]'NonPublic, Static').Invoke($null, @())
if ([Nautilus.Handlers.LanguageHandler]::Lines['English'][$nameKey] -ne $expectedName -or
    [Nautilus.Handlers.LanguageHandler]::Lines['English'][$tooltipKey] -ne $expectedTooltip) { throw 'Prefab fallback overwrote language-file text' }
if ([Nautilus.Handlers.LanguageHandler]::Lines.Count -ne 2) { throw 'Target suffix registered as a separate language' }
Write-Output "PASS: $target localization; $($itemIds.Count) item names/tooltips, $($keys.Count) referenced keys, English/Czech placeholders, target overrides and registration fallback protection"
