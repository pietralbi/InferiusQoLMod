$ErrorActionPreference = 'Stop'
$source = Get-Content (Join-Path $PSScriptRoot '../InferiusQoL/Features/SeatruckCharging/SeatruckSlotCompatibility.cs') -Raw
$source = $source.Replace('namespace InferiusQoL.Features.SeatruckCharging;', 'namespace InferiusQoL.Features.SeatruckCharging {')
$source = $source.Replace('#endif', "}`n#endif")
$scanner = Get-Content (Join-Path $PSScriptRoot '../InferiusQoL/Features/MobileResourceScanner/MobileResourceScannerFeature.cs') -Raw
function Extract-Method([string]$signature) {
    $start = $scanner.IndexOf($signature, [StringComparison]::Ordinal)
    if ($start -lt 0) { throw "Missing method: $signature" }
    $brace = $scanner.IndexOf('{', $start)
    $end = $brace + 1
    $depth = 1
    while ($depth -gt 0) {
        if ($scanner[$end] -eq '{') { $depth++ }
        if ($scanner[$end] -eq '}') { $depth-- }
        $end++
    }
    $scanner.Substring($start, $end - $start)
}
$scannerMethods = (Extract-Method 'private static bool TryGetPilotedVehicleWithModule(') + "`n" + (Extract-Method 'private static bool IsVehicleModuleEquipped(')
$stubs = @'
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
namespace HarmonyLib {
    public class HarmonyPatch : Attribute { public HarmonyPatch() {} public HarmonyPatch(Type t, string m) {} }
    public class CodeInstruction {
        public OpCode opcode; public object operand;
        public List<object> labels = new List<object>();
        public CodeInstruction(OpCode op, object value) { opcode = op; operand = value; }
    }
    public static class AccessTools {
        public static FieldInfo Field(Type t, string n) => t.GetField(n, (BindingFlags)60);
        public static MethodInfo Method(Type t, string n) => t.GetMethod(n, (BindingFlags)60);
    }
    public static class PatchProcessor {
        public static IEnumerable<CodeInstruction> GetOriginalInstructions(MethodBase method) => new CodeInstruction[0];
    }
}
public enum TechType { None, SeaTruckUpgradeHull1, SeaTruckUpgradeHull2, SeaTruckUpgradeHull3, Scanner, Other }
public enum EquipmentType { None, SeaTruckModule }
public static class TechData {
    public static EquipmentType GetEquipmentType(TechType tech) => tech == TechType.Scanner || tech == TechType.None ? EquipmentType.None : EquipmentType.SeaTruckModule;
}
public class Transform {
    public Dictionary<string, InventoryItem> Children = new Dictionary<string, InventoryItem>();
    public int childCount => Children.Count;
    public Child GetChild(int index) => new Child { Pickup = Children.Values.ElementAt(index).item };
}
public class Child { public Pickupable Pickup; public T GetComponent<T>() where T : class => Pickup as T; }
public class ChildObjectIdentifier : UnityObject { public Transform transform = new Transform(); }
public static class StorageHelper {
    public static Dictionary<string, InventoryItem> ScanItems(Transform root) {
        // Native ScanItems constructs wrappers even for equipped objects.
        // Pickupable.SetInventoryItem removes their previous container binding.
        return root.Children.ToDictionary(p => p.Key, p => new InventoryItem(p.Value.item));
    }
}
namespace InferiusQoL {
    public static class Plugin { public static TestLog Logger = new TestLog(); }
    public class TestLog { public void LogWarning(string text) {} }
}
public class UnityObject {
    public bool Destroyed;
    public static bool operator ==(UnityObject a, UnityObject b) {
        bool x = ReferenceEquals(a, null) || (!ReferenceEquals(a, null) && a.Destroyed);
        bool y = ReferenceEquals(b, null) || (!ReferenceEquals(b, null) && b.Destroyed);
        return x || y ? x == y : ReferenceEquals(a, b);
    }
    public static bool operator !=(UnityObject a, UnityObject b) => !(a == b);
    public override bool Equals(object o) => ReferenceEquals(this, o);
    public override int GetHashCode() => base.GetHashCode();
}
public class Pickupable : UnityObject {
    public TechType Tech; public InventoryItem inventoryItem;
    public TechType GetTechType() => Tech;
    public void SetInventoryItem(InventoryItem next) {
        if (inventoryItem != next) {
            inventoryItem?.container?.RemoveItem(inventoryItem);
            inventoryItem = next;
        }
    }
}
public class InventoryItem {
    private Pickupable pickup; public Equipment container;
    public bool ignoreForSorting;
    public Pickupable item { get => pickup; set { pickup = value; value?.SetInventoryItem(this); } }
    public InventoryItem() {}
    public InventoryItem(Pickupable p) { item = p; }
}
public class Equipment {
    public Dictionary<string, InventoryItem> Items = new Dictionary<string, InventoryItem>();
    public HashSet<string> Slots = new HashSet<string>();
    public int RestoreFailures;
    public int AddAttempts;
    public Action<string, InventoryItem> OnEquip;
    public bool AddSlot(string id) {
        if (!Slots.Add(id)) return false;
        Items.Add(id, null);
        return true;
    }
    public void AddSlots(string[] ids) { foreach (var id in ids) AddSlot(id); }
    public bool GetFreeSlot(EquipmentType type, out string slot) {
        slot = Slots.FirstOrDefault(id => !Items.ContainsKey(id) || Items[id] == null);
        return slot != null;
    }
    public bool AddItem(string slot, InventoryItem item) {
        AddAttempts++;
        if (!Slots.Contains(slot) || (Items.ContainsKey(slot) && Items[slot] != null)
            || GetCount(item.item.Tech) > 0) return false;
        Items[slot] = item;
        item.container = this;
        OnEquip?.Invoke(slot, item);
        return true;
    }
    public void RemoveItem(InventoryItem item) {
        string slot = Items.Where(p => ReferenceEquals(p.Value, item)).Select(p => p.Key).FirstOrDefault();
        if (slot != null) Items[slot] = null;
        item.container = null;
    }
    public InventoryItem GetItemInSlot(string slot) => Items.TryGetValue(slot, out var item) ? item : null;
    public static bool IsCompatible(EquipmentType item, EquipmentType slot) => item == slot;
    // Match the native RestoreEquipment order: Clear, AddSlot, AddItem,
    // synchronous NotifyEquip, then move to the next serialized slot.
    public void RestoreEquipment(Dictionary<string, InventoryItem> saved) {
        Items.Clear(); Slots.Clear(); RestoreFailures = 0;
        foreach (var entry in saved) {
            if (!AddSlot(entry.Key)) { RestoreFailures++; continue; }
            if (entry.Value == null) continue;
            Items[entry.Key] = entry.Value;
            entry.Value.container = this;
            OnEquip?.Invoke(entry.Key, entry.Value);
        }
    }
    public Dictionary<string, InventoryItem>.Enumerator GetEquipment() => Items.GetEnumerator();
    public int GetCount(TechType tech) => Items.Values.Count(i => i?.item != null && i.item.Tech == tech);
}
public class CrushDamage : UnityObject {
    public float extraCrushDepth; public int Writes;
    public void SetExtraCrushDepth(float depth) { extraCrushDepth = depth; Writes++; }
}
public class SeaTruckUpgrades : UnityObject {
    // Mutable so the harness can model SlotExtender's reflective replacement
    // on modern .NET, which forbids writes to static readonly fields.
    private static string[] slotIDs = Enumerable.Range(1, 4).Select(i => "SeaTruckModule" + i).ToArray();
    public static void SetSlots(int n) { slotIDs = Enumerable.Range(1, n).Select(i => "SeaTruckModule" + i).ToArray(); }
    public static readonly Dictionary<TechType, float> crushDepths = new Dictionary<TechType, float> {
        { TechType.SeaTruckUpgradeHull1, 150 }, { TechType.SeaTruckUpgradeHull2, 500 }, { TechType.SeaTruckUpgradeHull3, 850 }
    };
    public Dictionary<string, int> slotIndexes = new Dictionary<string, int>();
    public float[] quickSlotTimeUsed = new float[4], quickSlotCooldown = new float[4], quickSlotCharge = new float[4];
    public Equipment modules = new Equipment(); public CrushDamage crushDamage = new CrushDamage();
    public ChildObjectIdentifier modulesRoot = new ChildObjectIdentifier();
}
public class Vehicle : UnityObject { public Equipment modules = new Equipment(); }
public class SeaTruckMotor : UnityObject { public SeaTruckUpgrades upgrades = new SeaTruckUpgrades(); }
public class SeaTruckSegment : UnityObject { public SeaTruckMotor motor; }
public class Player : UnityObject {
    public static Player main; public Vehicle Vehicle; public SeaTruckSegment Segment;
    public Vehicle GetVehicle() { if (Destroyed) throw new Exception("Destroyed player accessed"); return Vehicle; }
    public T GetComponentInParent<T>() where T : class { if (Destroyed) throw new Exception("Destroyed player accessed"); return Segment as T; }
}
public static class MobileResourceScannerVehicleModule { public static TechType TechType = TechType.Scanner; }
public static class ScannerPlayerTests {
    private class ScannerVehicleContext {
        public Vehicle Vehicle; public SeaTruckMotor Seatruck;
        public ScannerVehicleContext(Vehicle v) { Vehicle = v; }
        public ScannerVehicleContext(SeaTruckMotor v) { Seatruck = v; }
    }
    private static ScannerVehicleContext _cachedVehicleContext;
'@
$harness = @'
    public static void Run() {
        Player.main = null;
        if (TryGetPilotedVehicleWithModule(out var c)) throw new Exception("Null player accepted");
        Player.main = new Player { Destroyed = true };
        if (TryGetPilotedVehicleWithModule(out c)) throw new Exception("Destroyed player accepted");
        Player.main = new Player();
        if (TryGetPilotedVehicleWithModule(out c)) throw new Exception("Swimming player accepted");
        var motor = new SeaTruckMotor();
        motor.upgrades.modules.Items["SeaTruckModule8"] = new InventoryItem { item = new Pickupable { Tech = TechType.Scanner } };
        Player.main.Segment = new SeaTruckSegment { motor = motor };
        if (!TryGetPilotedVehicleWithModule(out c) || c.Seatruck != motor) throw new Exception("Seatruck scanner not detected");
        Player.main.Segment.Destroyed = true;
        if (TryGetPilotedVehicleWithModule(out c)) throw new Exception("Destroyed segment accepted");
        Player.main = new Player { Vehicle = new Vehicle() };
        Player.main.Vehicle.modules.Items["PrawnModule1"] = new InventoryItem { item = new Pickupable { Tech = TechType.Scanner } };
        if (!TryGetPilotedVehicleWithModule(out c) || c.Vehicle != Player.main.Vehicle) throw new Exception("Prawn scanner not detected");
        Console.WriteLine("PASS: scanner source resolution with null/destroyed players and segments, swimming, Seatruck and Prawn");
    }
}
public static class SeatruckSlotTests {
    static int checks;
    static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    static object Invoke(string patch, string method, params object[] args) {
        var t = typeof(InferiusQoL.Features.SeatruckCharging.SeatruckSlotCompatibility).GetNestedType(patch, BindingFlags.NonPublic);
        return t.GetMethod(method, (BindingFlags)60).Invoke(null, args);
    }
    public static void Run() {
        SeaTruckUpgrades.SetSlots(12);
        // Regression: the previous fix pre-created later serialized slots
        // from the first restored module's equip callback, losing those items.
        var loaded = new SeaTruckUpgrades();
        var solar = new InventoryItem { item = new Pickupable { Tech = TechType.Other } };
        var hull = new InventoryItem { item = new Pickupable { Tech = TechType.SeaTruckUpgradeHull2 } };
        loaded.modules.OnEquip = (slot, item) => {
            Invoke("EquipmentChangePatch", "Prefix", loaded);
            Invoke("EquipmentChangePatch", "Postfix", loaded, item.item.Tech);
        };
        var saved = new Dictionary<string, InventoryItem> {
            { "SeaTruckModule2", solar }, { "SeaTruckModule4", hull }, { "SeaTruckModule12", null }
        };
        loaded.modules.RestoreEquipment(saved);
        Check(loaded.modules.RestoreFailures == 0, "Equip callback pre-created a later saved slot during RestoreEquipment");
        Check(ReferenceEquals(loaded.modules.Items["SeaTruckModule2"], solar)
            && ReferenceEquals(loaded.modules.Items["SeaTruckModule4"], hull), "Solar or depth module lost while loading");
        Check(loaded.modules.Slots.Count == saved.Count, "Synchronization changed equipment topology during restoration");
        // Native UnlockDefaultModuleSlots runs after TransferEquipment returns.
        loaded.modules.AddSlots(Enumerable.Range(1, 12).Select(i => "SeaTruckModule" + i).ToArray());
        Invoke("LifecyclePatch", "Postfix", loaded);
        Check(loaded.crushDamage.extraCrushDepth == 500 && loaded.modules.Slots.Count == 12, "Loaded depth/slots not restored");
        loaded.modules.RestoreEquipment(saved); // Loading a second time in the same process.
        Check(loaded.modules.RestoreFailures == 0 && ReferenceEquals(loaded.modules.Items["SeaTruckModule4"], hull), "Module lost on repeated restore");

        // A save made after the old failure can retain the skipped original
        // object under modulesRoot even though its equipment entry is gone.
        var damaged = new SeaTruckUpgrades();
        damaged.modules.AddSlots(Enumerable.Range(1, 12).Select(i => "SeaTruckModule" + i).ToArray());
        damaged.modules.Items["SeaTruckModule2"] = solar;
        solar.container = damaged.modules;
        hull.container = null;
        damaged.modulesRoot.transform.Children["solar-uid"] = solar;
        damaged.modulesRoot.transform.Children["depth-uid"] = hull;
        var unrelated = new InventoryItem { item = new Pickupable { Tech = TechType.Scanner } };
        damaged.modulesRoot.transform.Children["other-uid"] = unrelated;
        Invoke("LoadPatch", "Postfix", damaged);
        Check(ReferenceEquals(damaged.modules.Items["SeaTruckModule2"], solar)
            && ReferenceEquals(solar.item.inventoryItem, solar) && ReferenceEquals(solar.container, damaged.modules),
            "Recovery scan detached the equipped solar module or replaced its inventory wrapper");
        Check(damaged.modules.Items.Values.Count(i => ReferenceEquals(i, hull)) == 1, "Original orphaned depth module was not reattached exactly once");
        Check(damaged.crushDamage.extraCrushDepth == 500 && damaged.modules.GetCount(TechType.Other) == 1, "Recovery damaged solar module or failed to refresh depth");
        Check(!damaged.modules.Items.Values.Contains(unrelated), "Recovery claimed an unrelated object");
        Invoke("LoadPatch", "Postfix", damaged);
        Check(damaged.modules.GetCount(TechType.SeaTruckUpgradeHull2) == 1, "Repeated recovery duplicated a depth module");
        // Regression for the user's next load: depth is equipped, solar is
        // unassigned, and another MK1 object must not trigger a duplicate warning.
        var solarRecovery = new SeaTruckUpgrades();
        solarRecovery.modules.AddSlots(Enumerable.Range(1, 12).Select(i => "SeaTruckModule" + i).ToArray());
        var installedHull = new InventoryItem { item = new Pickupable { Tech = TechType.SeaTruckUpgradeHull1 } };
        installedHull.ignoreForSorting = true;
        solarRecovery.modules.AddItem("SeaTruckModule2", installedHull);
        var orphanSolar = new InventoryItem { item = new Pickupable { Tech = TechType.Other } };
        var duplicateHull = new InventoryItem { item = new Pickupable { Tech = TechType.SeaTruckUpgradeHull1 } };
        solarRecovery.modulesRoot.transform.Children["hull-installed"] = installedHull;
        solarRecovery.modulesRoot.transform.Children["hull-duplicate"] = duplicateHull;
        solarRecovery.modulesRoot.transform.Children["solar-orphan"] = orphanSolar;
        int attempts = solarRecovery.modules.AddAttempts;
        Invoke("LoadPatch", "Postfix", solarRecovery);
        Check(ReferenceEquals(solarRecovery.modules.Items["SeaTruckModule2"], installedHull)
            && ReferenceEquals(installedHull.item.inventoryItem, installedHull), "Recovery changed the installed depth module or its wrapper");
        Check(solarRecovery.modules.GetCount(TechType.Other) == 1 && ReferenceEquals(orphanSolar.item.inventoryItem, orphanSolar)
            && ReferenceEquals(orphanSolar.container, solarRecovery.modules), "Orphaned solar module not recovered using its original wrapper");
        Check(solarRecovery.modules.AddAttempts == attempts + 1 && duplicateHull.container == null,
            "Recovery attempted to add a duplicate depth type instead of skipping it silently");
        Invoke("LoadPatch", "Postfix", solarRecovery);
        Check(solarRecovery.modules.AddAttempts == attempts + 1, "Repeated load attempted another duplicate upgrade");
        var full = new SeaTruckUpgrades();
        full.modules.AddSlots(new[] { "SeaTruckModule1" }); full.modules.Items["SeaTruckModule1"] = solar;
        full.modulesRoot.transform.Children["depth-uid"] = hull;
        Check(InferiusQoL.Features.SeatruckCharging.SeatruckSlotCompatibility.RecoverOrphanedModules(full) == 0
            && ReferenceEquals(full.modules.Items["SeaTruckModule1"], solar), "Recovery replaced an occupied slot");
        var empty = new SeaTruckUpgrades();
        empty.modules.AddSlots(new[] { "SeaTruckModule1" });
        Check(InferiusQoL.Features.SeatruckCharging.SeatruckSlotCompatibility.RecoverOrphanedModules(empty) == 0
            && empty.modules.GetCount(TechType.SeaTruckUpgradeHull2) == 0, "Recovery invented a missing module");

        var truck = new SeaTruckUpgrades(); var equipment = truck.modules;
        equipment.AddSlots(Enumerable.Range(1, 12).Select(i => "SeaTruckModule" + i).ToArray());
        truck.quickSlotCooldown[0] = 13; truck.quickSlotCharge[3] = 2; truck.quickSlotTimeUsed[0] = 42;
        Invoke("LifecyclePatch", "Postfix", truck);
        Check(truck.quickSlotCooldown.Length == 12 && truck.quickSlotCharge.Length == 12 && truck.quickSlotTimeUsed.Length == 12, "Short arrays not repaired");
        Check(truck.quickSlotCooldown[0] == 13 && truck.quickSlotTimeUsed[0] == 42 && truck.quickSlotCharge[3] == 2, "Existing cooldown/charge lost");
        Check(ReferenceEquals(truck.modules, equipment) && equipment.Slots.Count == 12 && truck.slotIndexes["SeaTruckModule12"] == 11, "Equipment/index map not reconciled");
        for (int slot = 1; slot <= 12; slot++) {
            string id = "SeaTruckModule" + slot;
            foreach (var entry in SeaTruckUpgrades.crushDepths) {
                equipment.Items[id] = new InventoryItem { item = new Pickupable { Tech = entry.Key } };
                Invoke("EquipmentChangePatch", "Prefix", truck);
                truck.crushDamage.extraCrushDepth = 0; // Model a stale vanilla slot read.
                Invoke("EquipmentChangePatch", "Postfix", truck, entry.Key);
                Check(truck.crushDamage.extraCrushDepth == entry.Value, "Depth module swap failed in " + id);
                equipment.Items.Remove(id);
                Invoke("EquipmentChangePatch", "Postfix", truck, entry.Key);
                Check(truck.crushDamage.extraCrushDepth == 0, "Removed depth module still active");
            }
        }
        equipment.Items["SeaTruckModule1"] = new InventoryItem { item = new Pickupable { Tech = TechType.SeaTruckUpgradeHull1 } };
        equipment.Items["SeaTruckModule12"] = new InventoryItem { item = new Pickupable { Tech = TechType.SeaTruckUpgradeHull3 } };
        Invoke("PilotPatch", "Prefix", truck);
        Check(truck.crushDamage.extraCrushDepth == 850, "Highest depth tier not selected on pilot entry");
        equipment.Items.Remove("SeaTruckModule12");
        Invoke("EquipmentChangePatch", "Postfix", truck, TechType.SeaTruckUpgradeHull3);
        Check(truck.crushDamage.extraCrushDepth == 150, "Lower tier not restored");
        int writes = truck.crushDamage.Writes;
        Invoke("LifecyclePatch", "Postfix", truck);
        Check(truck.crushDamage.Writes == writes, "Unchanged depth emitted duplicate updates");
        foreach (int invalid in new[] { -1, 12, 20 }) {
            object[] args = { truck, invalid, 0f };
            Check(!(bool)Invoke("ProgressPatch", "Prefix", args) && (float)args[2] == 1, "Invalid HUD index was not handled");
        }
        truck.quickSlotCooldown = new float[4];
        object[] valid = { truck, 11, 0f };
        Check((bool)Invoke("ProgressPatch", "Prefix", valid) && truck.quickSlotCooldown.Length == 12, "Valid extra slot not repaired before progress query");
        var field = typeof(SeaTruckUpgrades).GetField("slotIDs", (BindingFlags)60);
        var read = new HarmonyLib.CodeInstruction(OpCodes.Ldsfld, field);
        read.labels.Add(new object());
        var untouched = new HarmonyLib.CodeInstruction(OpCodes.Nop, null);
        var result = ((IEnumerable<HarmonyLib.CodeInstruction>)Invoke("SlotReadsPatch", "Transpiler", (object)new[] { read, untouched })).ToArray();
        Check(((FieldInfo)result[0].operand).DeclaringType == typeof(InferiusQoL.Features.SeatruckCharging.SeatruckSlotCompatibility), "Readonly slot read not replaced");
        Check(ReferenceEquals(result[0], read) && read.labels.Count == 1 && ReferenceEquals(result[1], untouched), "Transpiler changed labels or unrelated instructions");
        SeaTruckUpgrades.SetSlots(4);
        truck = new SeaTruckUpgrades();
        truck.modules.AddSlots(Enumerable.Range(1, 4).Select(i => "SeaTruckModule" + i).ToArray());
        Invoke("LifecyclePatch", "Postfix", truck);
        Check(truck.quickSlotCooldown.Length == 4 && truck.modules.Slots.Count == 4, "Vanilla truck gained extra slots");
        Console.WriteLine("PASS: " + checks + " Seatruck lifecycle, cooldown, depth swap/removal and transpiler checks");
    }
}
'@
Add-Type -TypeDefinition ($stubs + "`n" + $scannerMethods + "`n" + $harness + "`n" + $source) -CompilerOptions '/define:BELOWZERO', '/nowarn:8632'
[ScannerPlayerTests]::Run()
[SeatruckSlotTests]::Run()
