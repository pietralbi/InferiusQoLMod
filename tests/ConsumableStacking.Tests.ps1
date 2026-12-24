# Exercise the production eligibility rules and BZ feeding patch without Unity.
param([switch]$Subnautica)
$ErrorActionPreference = 'Stop'
$sources = @(
    '../InferiusQoL/Features/InventoryStacking/StackRules.cs',
    '../InferiusQoL/Features/InventoryStacking/StackQuality.cs',
    '../InferiusQoL/Features/InventoryStacking/Patches/SnowStalker_FruitStackConsume_Patch.cs'
) | ForEach-Object {
    $source = Get-Content (Join-Path $PSScriptRoot $_) -Raw
    $source = $source -replace '(?m)^namespace ([\w.]+);', 'namespace $1 {'
    if ($source.StartsWith('#if BELOWZERO')) {
        $source = $source -replace '#endif\s*$', "}`n#endif"
    } else { $source += "`n}" }
    $source
}
$stubs = @'
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
namespace UnityEngine {
    public class Object {
        static int nextId;
        readonly int id = ++nextId;
        public int GetInstanceID() => id;
        public bool Destroyed;
        public static void Destroy(Object target) { if (target != null) target.Destroyed = true; }
    }
    public class GameObject : Object {
        public bool activeSelf = true;
        public readonly List<Component> components = new List<Component>();
        public T GetComponent<T>() => components.OfType<T>().FirstOrDefault();
        public T Add<T>() where T : Component, new() {
            var result = new T { gameObject = this }; components.Add(result); return result;
        }
        public void SetActive(bool active) { activeSelf = active; }
    }
    public class Component : Object {
        public GameObject gameObject;
        public T GetComponent<T>() => gameObject.GetComponent<T>();
        public T GetComponentInChildren<T>(bool inactive) => GetComponent<T>();
        public T[] GetComponentsInChildren<T>(bool inactive) => gameObject.components.OfType<T>().ToArray();
    }
    public class Behaviour : Component { public bool enabled = true; }
    public static class Time { public static float time; }
    public static class Mathf {
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static float Max(float a, float b, float c) => Math.Max(a, Math.Max(b, c));
    }
}
public enum TechType { None, FirstAidKit = 442, SnowBall = 4020, SnowStalkerFruit = 6000,
    SpinnerFish, Symbiote, ArcticPeeper, ArrowRay, NootFish, Triops, FeatherFish, FeatherFishRed, DiscusFish }
public class Pickupable : UnityEngine.Component {
    public TechType Tech;
    public int Count = 1;
    public TechType GetTechType() => Tech;
}
public class DayNightCycle {
    public static DayNightCycle main;
    public float timePassedAsFloat;
}
public class Eatable : UnityEngine.Component {
    public bool allowOverfill, despawns, decomposes, decayPaused;
    public float despawnDelay, foodValue, waterValue, stomachVolume, kDecayRate, timeDecayStart, timeDecayPause;
    public bool IsRotten() => false;
    public void SetDecomposes(bool value) { decomposes = value; }
}
public class PlayerTool : UnityEngine.Component {}
public class PickupableStorage : UnityEngine.Component {}
public class Oxygen : UnityEngine.Component {}
public interface IBattery {}
public class WaterParkCreature : UnityEngine.Behaviour {}
public class SnowStalkerGoToPlayerWithFruit { public void OnEat() {} }
public class SnowStalkerBabyInteractions { private void StopInteraction() {} }
namespace HarmonyLib {
    public class HarmonyPatch : Attribute {}
    public class HarmonyTargetMethods : Attribute {}
    public class HarmonyTranspiler : Attribute {}
    public static class AccessTools {
        public static MethodInfo Method(Type type, string name, Type[] args = null) =>
            args == null ? type.GetMethod(name, BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            : type.GetMethod(name, args);
    }
    public class CodeInstruction {
        public OpCode opcode; public object operand;
        public readonly List<Label> labels = new List<Label>();
        public CodeInstruction(OpCode op, object value = null) { opcode = op; operand = value; }
        public bool Calls(MethodInfo method) => opcode == OpCodes.Call && Equals(operand, method);
    }
}
namespace InferiusQoL.Features.InventoryStacking {
    internal static class StackConfig {
        public static bool ConsumablesStackable = true, FirstAidKitsStackable = true, VehicleUpgradesStackable = false;
    }
    internal static class StackFlareState {
        public static bool IsFlare(Pickupable p) => false;
        public static bool IsUnusedFlare(Pickupable p) => false;
        public static bool CanMerge(Pickupable a, Pickupable b) => true;
    }
    internal static class Stack {
        public static int CountOf(Pickupable p) => p.Count;
        public static void Add(Pickupable p, int delta) { p.Count += delta; }
    }
    internal static class StackIconRefresher {
        public static int Refreshes;
        public static void Trigger() { Refreshes++; }
    }
    public static class ConsumableStackingTests {
        static int assertions;
        static void Check(bool pass, string message) { assertions++; if (!pass) throw new Exception(message); }
        static Pickupable Item(TechType tech, bool tool = false, bool eatable = false) {
            var go = new UnityEngine.GameObject(); var p = go.Add<Pickupable>(); p.Tech = tech;
            if (tool) go.Add<PlayerTool>();
            if (eatable) go.Add<Eatable>();
            return p;
        }
        public static string Run() {
            var water = Item((TechType)4500, eatable: true);
            var food = Item((TechType)4510, eatable: true);
            var fish = Item((TechType)2501); fish.gameObject.Add<WaterParkCreature>();
            var medkit = Item(TechType.FirstAidKit);
            var tool = Item((TechType)510, tool: true);
            Check(StackRules.CanStack(water) && StackRules.CanStack(food) && StackRules.CanStack(fish), "Water, food and live catch stack");
            Check(!StackRules.CanStack(tool), "Ordinary tools remain unstackable");
#if BELOWZERO
            var snowball = Item(TechType.SnowBall, tool: true);
            Check(StackRules.CanStack(snowball) && StackRules.IsConsumableStackingCandidate(snowball), "Snowballs use the consumable pickup merge");
            DayNightCycle.main = new DayNightCycle { timePassedAsFloat = 100f };
            var frozen = Item(TechType.SnowBall, tool: true, eatable: true);
            var fresh = Item(TechType.SnowBall, tool: true, eatable: true);
            var split = Item(TechType.SnowBall, tool: true, eatable: true);
            var frozenQuality = frozen.GetComponent<Eatable>();
            var freshQuality = fresh.GetComponent<Eatable>();
            frozenQuality.waterValue = freshQuality.waterValue = 5f;
            frozenQuality.kDecayRate = freshQuality.kDecayRate = 0.05f;
            frozenQuality.decomposes = freshQuality.decomposes = true;
            frozenQuality.decayPaused = true;
            frozenQuality.timeDecayPause = 80f;
            frozenQuality.timeDecayStart = 20f;
            freshQuality.timeDecayStart = 80f;
            StackQuality.AverageInto(frozen, 3, fresh, 1);
            Check(frozenQuality.decayPaused && frozenQuality.timeDecayStart == 30f,
                "Snowball melt averages by quantity using each item's decay clock");
            StackQuality.CopyForSplit(frozen, split);
            var splitQuality = split.GetComponent<Eatable>();
            Check(splitQuality.decayPaused && splitQuality.timeDecayPause == 80f && splitQuality.timeDecayStart == 30f,
                "Split snowballs retain the stack's melt level");
            var fruit = Item(TechType.SnowStalkerFruit, tool: true, eatable: true);
            var fruitWithoutEatable = Item(TechType.SnowStalkerFruit, tool: true);
            Check(StackRules.CanStack(fruit), "Preston's Delight bypasses held-tool exclusion");
            Check(StackRules.CanStack(fruitWithoutEatable), "Fruit eligibility does not depend on Eatable initialization");
            Check(StackRules.IsConsumableStackingCandidate(fruitWithoutEatable), "Fruit triggers the post-pickup merge pass");
            var storedFruit = Item(TechType.SnowStalkerFruit, tool: true); storedFruit.gameObject.Add<PickupableStorage>();
            Check(!StackRules.CanStack(storedFruit), "Storage exclusion retains priority");
#endif
            StackConfig.ConsumablesStackable = false;
            Check(!StackRules.CanStack(water) && !StackRules.CanStack(food) && !StackRules.CanStack(fish), "Consumable toggle invalidates eligibility cache");
            Check(StackRules.CanStack(medkit), "First aid option remains independent");
            Check(StackRules.CanStack(Item((TechType)1)), "Raw materials remain stackable");
#if BELOWZERO
            Check(!StackRules.CanStack(snowball) && !StackRules.IsConsumableStackingCandidate(snowball), "Disabled consumables excludes snowballs");
            Check(!StackRules.CanStack(fruit) && !StackRules.CanStack(fruitWithoutEatable), "Disabled consumables excludes fruit");
            Check(!StackRules.IsConsumableStackingCandidate(fruit), "Disabled fruit cannot trigger pickup merge");
            StackConfig.ConsumablesStackable = true;
            Check(StackRules.CanStack(fruit) && StackRules.IsConsumableStackingCandidate(fruit), "Re-enabling restores fruit stacking and merge");
            StackConfig.ConsumablesStackable = false;
            fruit.Count = 3;
            Patches.SnowStalker_FruitStackConsume_Patch.ConsumeFruit(fruit.gameObject);
            Check(fruit.Count == 2 && !fruit.gameObject.Destroyed, "Adult feeding uses one fruit even after option disabled");
            fruit.gameObject.SetActive(false);
            Patches.SnowStalker_FruitStackConsume_Patch.ConsumeFruit(fruit.gameObject);
            Check(fruit.Count == 1 && fruit.gameObject.activeSelf && !fruit.gameObject.Destroyed, "Baby feeding restores hidden remainder");
            Check(StackIconRefresher.Refreshes == 2, "Feeding refreshes stack count");
            Patches.SnowStalker_FruitStackConsume_Patch.ConsumeFruit(fruit.gameObject);
            Check(fruit.gameObject.Destroyed, "Final fruit uses native destruction");
            food.Count = 4;
            Patches.SnowStalker_FruitStackConsume_Patch.ConsumeFruit(food.gameObject);
            Check(food.gameObject.Destroyed && food.Count == 4, "Other food retains native destruction behavior");
            var patch = typeof(Patches.SnowStalker_FruitStackConsume_Patch);
            var targets = ((IEnumerable<MethodBase>)patch.GetMethod("TargetMethods", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null)).ToArray();
            Check(targets.Length == 2 && targets[0].DeclaringType == typeof(SnowStalkerGoToPlayerWithFruit)
                && targets[0].Name == "OnEat" && targets[1].DeclaringType == typeof(SnowStalkerBabyInteractions)
                && targets[1].Name == "StopInteraction", "Patch both native destruction points");
            var destroy = typeof(UnityEngine.Object).GetMethod("Destroy");
            var call = new HarmonyLib.CodeInstruction(OpCodes.Call, destroy);
            var other = new HarmonyLib.CodeInstruction(OpCodes.Nop);
            var input = new[] { other, call };
            var output = ((IEnumerable<HarmonyLib.CodeInstruction>)patch.GetMethod("Transpiler", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { input })).ToArray();
            Check(output[0] == other && output[1] == call && ((MethodInfo)call.operand).Name == "ConsumeFruit",
                "Replace only destruction call while preserving instruction metadata");
#endif
            return assertions + " consumable stacking checks passed";
        }
    }
}
'@
$target = if ($Subnautica) { 'SUBNAUTICA' } else { 'BELOWZERO' }
Add-Type -TypeDefinition ($stubs + "`n" + ($sources -join "`n")) -CompilerOptions @("/define:$target", '/nullable:disable')
[InferiusQoL.Features.InventoryStacking.ConsumableStackingTests]::Run()
