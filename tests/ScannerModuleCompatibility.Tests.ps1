$ErrorActionPreference = 'Stop'
$modulePath = Join-Path $PSScriptRoot '../InferiusQoL/Features/MobileResourceScanner/MobileResourceScannerVehicleModule.cs'
$source = Get-Content $modulePath -Raw
# Exercise the production compatibility hook without loading Unity.
$patch = [regex]::Match($source, '(?s)private static class ScannerModuleEquipmentCompatibilityPatch\s*\{.*?\n    \}').Value
if (!$patch) { throw 'Missing scanner equipment compatibility patch' }
$patch = $patch.Replace('private static class', 'public static class').Replace('private static void Postfix', 'public static void Postfix')
$header = @'
public enum EquipmentType { None, ExosuitModule, SeaTruckModule, SeamothModule, ExosuitArm, Chip, VehicleModule, ScannerModule }
public static class ScannerModuleCompatibilityTests {
    public static EquipmentType ModuleEquipmentType = EquipmentType.None;
'@
$harness = @'
    public static void Run() {
        int assertions = 0;
        foreach (bool registered in new[] { false, true }) {
            ModuleEquipmentType = registered ? EquipmentType.ScannerModule : EquipmentType.None;
            foreach (bool original in new[] { false, true }) {
                foreach (EquipmentType item in System.Enum.GetValues(typeof(EquipmentType))) {
                    foreach (EquipmentType slot in System.Enum.GetValues(typeof(EquipmentType))) {
                        bool result = original;
                        ScannerModuleEquipmentCompatibilityPatch.Postfix(item, slot, ref result);
                        bool expected = registered && item == EquipmentType.ScannerModule
                            ? slot == EquipmentType.ExosuitModule || slot == EquipmentType.SeaTruckModule
                            : original;
                        if (result != expected) throw new System.Exception("Unexpected compatibility: " + item + " -> " + slot);
                        assertions++;
                    }
                }
            }
        }
        System.Console.WriteLine("PASS: " + assertions + " scanner slot compatibility checks; both BZ vehicles accepted, unrelated equipment unchanged");
    }
}
'@
Add-Type -TypeDefinition ($header + "`n" + $patch + "`n" + $harness)
[ScannerModuleCompatibilityTests]::Run()
