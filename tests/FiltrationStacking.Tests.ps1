# Production purifier patches against a four-row output container.
param([switch]$Subnautica)
$ErrorActionPreference = 'Stop'
$source = Get-Content (Join-Path $PSScriptRoot '../InferiusQoL/Features/InventoryStacking/Patches/FiltrationMachine_OutputStacks_Patch.cs') -Raw
$source = $source.Replace('namespace InferiusQoL.Features.InventoryStacking.Patches;', 'namespace InferiusQoL.Features.InventoryStacking.Patches {') + "`n}"
$stubs = @'
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using InferiusQoL.Features.InventoryStacking;
using InferiusQoL.Features.InventoryStacking.Patches;
namespace UnityEngine {
    public class GameObject {
        public Pickupable pickupable;
        public T GetComponent<T>() where T : class => pickupable as T;
    }
}
public enum TechType { Salt, BigFilteredWater, Other }
public class Pickupable {
    public TechType tech;
    public int count = 1;
    public bool compatible = true;
    public UnityEngine.GameObject gameObject;
    public Pickupable(TechType type) { tech = type; gameObject = new UnityEngine.GameObject { pickupable = this }; }
    public TechType GetTechType() => tech;
    public T GetComponent<T>() where T : class => this as T;
}
public class InventoryItem { public Pickupable item; }
public class ItemsContainer {
    public readonly List<InventoryItem> items = new List<InventoryItem>();
    public int GetCount(TechType tech) => items.Count(i => i.item.tech == tech);
    public List<InventoryItem> GetItems(TechType tech) => items.Where(i => i.item.tech == tech).ToList();
    public Pickupable Add(TechType tech, int count = 1) {
        if (items.Count >= 4) throw new Exception("Native output grid is full");
        var p = new Pickupable(tech) { count = count }; items.Add(new InventoryItem { item = p }); return p;
    }
}
public class StorageContainer { public ItemsContainer container = new ItemsContainer(); }
public class FiltrationMachine {
    public StorageContainer storageContainer = new StorageContainer();
    public int maxWater = 2, maxSalt = 2;
    public float constructed = 1f, timeRemainingWater = -1f, timeRemainingSalt = -1f;
    // Native conditions/timers, with GetCount routed through the tested transpiler's replacement.
    public void TryFilterWater() {
        if (!(timeRemainingWater > 0f) && FiltrationMachine_OutputStackCount_Patch.CountFilledOutputSlots(storageContainer.container, TechType.BigFilteredWater) < maxWater)
            timeRemainingWater = 840f;
    }
    public void TryFilterSalt() {
        if (!(timeRemainingSalt > 0f) && FiltrationMachine_OutputStackCount_Patch.CountFilledOutputSlots(storageContainer.container, TechType.Salt) < maxSalt)
            timeRemainingSalt = 420f;
    }
    private void UpdateFiltering() {}
#if BELOWZERO
    private bool Spawn(Pickupable prefab) => true;
#else
    private bool Spawn(UnityEngine.GameObject prefab) => true;
#endif
}
namespace HarmonyLib {
    public class HarmonyPatch : Attribute { public HarmonyPatch() {} public HarmonyPatch(Type type, string name) {} }
    public class HarmonyTargetMethods : Attribute {}
    public class HarmonyTranspiler : Attribute {}
    public class HarmonyPrefix : Attribute {}
    public static class AccessTools {
        public static MethodInfo Method(Type type, string name, Type[] args = null) =>
            args == null ? type.GetMethod(name, BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            : type.GetMethod(name, args);
    }
    public class CodeInstruction {
        public OpCode opcode; public object operand;
        public readonly List<Label> labels = new List<Label>();
        public CodeInstruction(OpCode op, object value = null) { opcode = op; operand = value; }
        public bool Calls(MethodInfo method) => (opcode == OpCodes.Call || opcode == OpCodes.Callvirt) && Equals(operand, method);
    }
}
namespace InferiusQoL.Features.InventoryStacking {
    internal static class StackConfig { public static int MaxStackSize = 10; public static bool ConsumablesStackable = true; }
    internal static class StackRules {
        public static bool CanStack(Pickupable p) => p.tech == TechType.Salt || (p.tech == TechType.BigFilteredWater && StackConfig.ConsumablesStackable);
    }
    internal static class Stack {
        public static int CountOf(Pickupable p) => p.count;
        public static void Add(Pickupable p, int delta) {
            p.count += delta;
            if (p.count > StackConfig.MaxStackSize) throw new Exception("Stack overflow");
        }
        public static int TotalStackUnits(ItemsContainer c, TechType tech) => c.GetItems(tech).Sum(i => i.item.count);
    }
    internal static class StackQuality {
        public static bool CanMerge(Pickupable a, Pickupable b) => a.compatible && b.compatible;
        public static void AverageInto(Pickupable a, int aUnits, Pickupable b, int bUnits) {}
    }
    internal static class StackIconRefresher { public static void Trigger() {} }
}
public static class FiltrationStackingTests {
    static int assertions;
    static void Check(bool pass, string message) { assertions++; if (!pass) throw new Exception(message); }
    static object Call(Type type, string name, params object[] args) => type.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
    static void Resume(FiltrationMachine machine) => Call(typeof(FiltrationMachine_Resume_OutputStacks_Patch), "Prefix", machine);
    static bool Produce(FiltrationMachine machine, TechType tech) {
        var prefab = new Pickupable(tech);
#if BELOWZERO
        object nativePrefab = prefab;
#else
        object nativePrefab = prefab.gameObject;
#endif
        var args = new object[] { machine, nativePrefab, false };
        bool useNative = (bool)Call(typeof(FiltrationMachine_Spawn_OutputStack_Patch), "Prefix", args);
        if (!useNative) return (bool)args[2];
        if (machine.storageContainer.container.items.Count >= 4) return false;
        machine.storageContainer.container.Add(tech); return true;
    }
    static int Slots(FiltrationMachine machine, TechType tech) => FiltrationMachine_OutputStackCount_Patch.CountFilledOutputSlots(machine.storageContainer.container, tech);
    public static string Run() {
        foreach (int cap in new[] { 2, 10, 100 }) {
            StackConfig.MaxStackSize = cap; StackConfig.ConsumablesStackable = true;
            var machine = new FiltrationMachine();
            var c = machine.storageContainer.container;
            c.Add(TechType.Salt, cap); var salt = c.Add(TechType.Salt);
            c.Add(TechType.BigFilteredWater, cap); var water = c.Add(TechType.BigFilteredWater);
            Check(Slots(machine, TechType.Salt) == 1 && Slots(machine, TechType.BigFilteredWater) == 1, "max+1 leaves room for both outputs");
            Resume(machine);
            Check(machine.timeRemainingSalt == 420f && machine.timeRemainingWater == 840f, "Both partial stacks resume");
            for (int n = 1; n < cap; n++) {
                Check(Produce(machine, TechType.Salt) && Produce(machine, TechType.BigFilteredWater), "Produce with every grid slot occupied");
            }
            Check(salt.count == cap && water.count == cap && c.items.Count == 4, "Both second stacks fill without new rows");
            machine.timeRemainingSalt = machine.timeRemainingWater = -1f;
            Resume(machine);
            Check(machine.timeRemainingSalt == -1f && machine.timeRemainingWater == -1f, "Stop at two full stacks each");
            Check(!Produce(machine, TechType.Salt) && !Produce(machine, TechType.BigFilteredWater), "Never overfill stacks or grid");
            salt.count--; Resume(machine);
            Check(machine.timeRemainingSalt == 420f && machine.timeRemainingWater == -1f, "Taking one salt resumes salt independently without removing a row");
            machine.timeRemainingSalt = 123f; Resume(machine);
            Check(machine.timeRemainingSalt == 123f, "Existing production progress is preserved");
            StackConfig.MaxStackSize = cap + 1; Resume(machine);
            Check(machine.timeRemainingWater == 840f, "Increasing stack size resumes stopped output");
        }
        StackConfig.MaxStackSize = 10; StackConfig.ConsumablesStackable = false;
        var disabled = new FiltrationMachine();
        disabled.storageContainer.container.Add(TechType.BigFilteredWater);
        disabled.storageContainer.container.Add(TechType.BigFilteredWater);
        Resume(disabled);
        Check(disabled.timeRemainingWater == -1f && disabled.timeRemainingSalt == 420f, "Disabled consumables retains two single waters and stackable salt");
        Check(!FiltrationMachine_Spawn_OutputStack_Patch.TryMergeOutput(disabled.storageContainer.container, new Pickupable(TechType.BigFilteredWater)), "Disabled water cannot merge");
        var unbuilt = new FiltrationMachine { constructed = 0.5f }; Resume(unbuilt);
        Check(unbuilt.timeRemainingWater == -1f && unbuilt.timeRemainingSalt == -1f, "Unbuilt machine stays idle");
        StackConfig.ConsumablesStackable = true;
        var incompatible = new ItemsContainer(); incompatible.Add(TechType.Salt).compatible = false;
        Check(!FiltrationMachine_Spawn_OutputStack_Patch.TryMergeOutput(incompatible, new Pickupable(TechType.Salt)), "Merge compatibility retained");
        Check(!FiltrationMachine_Spawn_OutputStack_Patch.TryMergeOutput(incompatible, new Pickupable(TechType.Other)), "Only purifier outputs merge");
        var patch = typeof(FiltrationMachine_OutputStackCount_Patch);
        var targets = ((IEnumerable<MethodBase>)Call(patch, "TargetMethods")).ToArray();
        Check(targets.Select(m => m.Name).SequenceEqual(new[] { "TryFilterWater", "TryFilterSalt" }), "Only purifier production counts change");
        var count = new HarmonyLib.CodeInstruction(OpCodes.Callvirt, typeof(ItemsContainer).GetMethod("GetCount"));
        var other = new HarmonyLib.CodeInstruction(OpCodes.Nop);
        var label = new DynamicMethod("Labels", typeof(void), Type.EmptyTypes).GetILGenerator().DefineLabel();
        count.labels.Add(label);
        var result = ((IEnumerable<HarmonyLib.CodeInstruction>)Call(patch, "Transpiler", new object[] { new[] { other, count } })).ToArray();
        Check(result[0] == other && result[1] == count && count.labels.Contains(label)
            && count.opcode == OpCodes.Call && ((MethodInfo)count.operand).Name == "CountFilledOutputSlots", "Transpiler preserves labels and replaces virtual count with static capacity count");
        return assertions + " filtration stacking checks passed";
    }
}
'@
$target = if ($Subnautica) { 'SUBNAUTICA' } else { 'BELOWZERO' }
Add-Type -TypeDefinition ($stubs + "`n" + $source) -CompilerOptions @("/define:$target", '/nullable:disable')
[FiltrationStackingTests]::Run()
