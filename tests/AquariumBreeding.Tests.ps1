# Exercises the production port with delayed prefab tasks and inventory substitutes.
# Run in a fresh pwsh process, optionally with -BelowZero.
param([switch]$BelowZero)
$ErrorActionPreference = 'Stop'
$source = Get-Content (Join-Path $PSScriptRoot '../InferiusQoL/Features/AquariumBreeding/AquariumBreedingFeature.cs') -Raw
$source = $source.Replace('namespace InferiusQoL.Features.AquariumBreeding;', 'namespace InferiusQoL.Features.AquariumBreeding {') + "`n}"
$stubs = @'
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
namespace BepInEx.Bootstrap {
    public static class Chainloader { public static Dictionary<string, object> PluginInfos = new(); }
}
namespace HarmonyLib {
    public class HarmonyPatch : Attribute { public HarmonyPatch(Type type, string method) {} }
}
namespace InferiusQoL.Config {
    public class InferiusConfig {
        public static InferiusConfig Instance = new();
        public bool AquariumBreedingEnabled = true;
        public int AquariumBreedingMinutes = 20;
    }
}
namespace InferiusQoL.Logging {
    public enum Category { Core }
    public static class QoLLog { public static void Warning(Category c, string s) {} }
}
namespace UnityEngine {
    public class Object {
        public static int Created, Destroyed;
        public static GameObject Instantiate(GameObject prefab) { Created++; return new GameObject(prefab.type, prefab.valid); }
        public static void Destroy(GameObject obj) { Destroyed++; }
    }
    public class GameObject : Object {
        public TechType type; public bool valid;
        public GameObject(TechType t, bool v = true) { type = t; valid = v; }
        public T GetComponent<T>() where T : class {
            if (typeof(T) == typeof(Pickupable)) return new Pickupable { gameObject = this } as T;
            return valid ? new AquariumFish() as T : null;
        }
    }
}
public enum TechType { Peeper = 13, Boomerang = 14 }
public class AquariumFish {}
public class Pickupable { public UnityEngine.GameObject gameObject; public void Pickup(bool b) {} }
public class InventoryItem { public Pickupable item; }
public struct Size { public int x, y; }
public static class TechData { public static Size GetItemSize(TechType t) => new Size { x = 1, y = 1 }; }
public class PrefabTask {
    public TechType type;
    public UnityEngine.GameObject GetResult() => CraftData.Missing ? null : new UnityEngine.GameObject(type, !CraftData.Invalid);
}
public static class CraftData {
    public static int Requests; public static bool Missing, Invalid;
    public static PrefabTask GetPrefabForTechTypeAsync(TechType type, bool b) { Requests++; return new PrefabTask { type = type }; }
}
public class DayNightCycle { public static DayNightCycle main = new(); public double timePassed; }
public class StorageContainer { public ItemsContainer container = new(); }
public class ItemsContainer {
    public Aquarium owner; public int Capacity = 10; public bool Reject;
    public List<InventoryItem> items = new();
    public int count => items.Count;
    public List<TechType> GetItemTypes() => items.Select(i => i.item.gameObject.type).Distinct().ToList();
    public int GetCount(TechType type) => items.Count(i => i.item.gameObject.type == type);
    public bool HasRoomFor(int x, int y) => count < Capacity;
    public InventoryItem AddItem(Pickupable p) {
        if (Reject || !HasRoomFor(1, 1)) return null;
        var item = new InventoryItem { item = p }; items.Add(item);
        AquariumTests.Call("Refresh", owner); return item;
    }
    public void RemoveOne(TechType t) {
        items.Remove(items.First(i => i.item.gameObject.type == t)); AquariumTests.Call("Refresh", owner);
    }
}
public class Aquarium {
    public StorageContainer storageContainer = new(); public bool subscribed = true, isActiveAndEnabled = true;
    public UnityEngine.GameObject[] trackObjects = new UnityEngine.GameObject[10];
    public List<IEnumerator> routines = new();
    public void StartCoroutine(IEnumerator routine) { if (routine.MoveNext()) routines.Add(routine); }
    public void Pump() { foreach (var r in routines.ToArray()) if (!r.MoveNext()) routines.Remove(r); }
}
public static class AquariumTests {
    static Type Feature => typeof(InferiusQoL.Features.AquariumBreeding.AquariumBreedingFeature);
    public static object Call(string method, params object[] args) => Feature.GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
    static void Check(bool pass, string label) { if (!pass) throw new Exception(label); }
    static void Enabled(bool enabled) { InferiusQoL.Config.InferiusConfig.Instance.AquariumBreedingEnabled = enabled; }
    static Aquarium Tank(int peepers = 2, int boomers = 0) {
        DayNightCycle.main = new DayNightCycle { timePassed = 1 }; Enabled(true);
        InferiusQoL.Config.InferiusConfig.Instance.AquariumBreedingMinutes = 10;
        CraftData.Missing = CraftData.Invalid = false;
        var a = new Aquarium(); a.storageContainer.container.owner = a;
        for (int i = 0; i < peepers + boomers; i++)
            a.storageContainer.container.items.Add(new InventoryItem { item = new Pickupable { gameObject = new UnityEngine.GameObject(i < peepers ? TechType.Peeper : TechType.Boomerang) } });
        Call("Tick", a); return a;
    }
    static void Due(Aquarium a, double time = 50) { DayNightCycle.main.timePassed = time; Call("Tick", a); }
    public static string Run() {
        Call("Init");
        Check((double)Feature.GetProperty("IntervalSeconds", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null) == 1200, "default matches both games' CreatureEgg hatch duration");
        Check((double)Call("NextBreedTime", TechType.Peeper, 1d) == 100, "default species offset scales to one day");
        InferiusQoL.Config.InferiusConfig.Instance.AquariumBreedingMinutes = 10;
        Check((double)Call("NextBreedTime", TechType.Peeper, 1d) == 50, "source species offset");
        Check((double)Call("NextBreedTime", TechType.Peeper, 51d) == 650, "source half-day interval");
        Check((double)Call("NextBreedTime", TechType.Peeper, 1251d) == 1850, "source day boundary");
        var a = Tank(1, 1); Due(a, 100); Check(a.routines.Count == 0, "mixed singletons cannot breed");
        a = Tank(5); Due(a); int requests = CraftData.Requests;
        Call("Tick", a); Check(CraftData.Requests == requests, "no concurrent batches while prefab loads");
        a.Pump(); a.Pump(); Check(a.storageContainer.container.count == 7, "one newborn per pair, odd fish ignored");
        Due(a); Check(a.routines.Count == 0, "exact-boundary newborn events cannot repeat a batch");
        Due(a, 649); Check(a.routines.Count == 0, "wait for next interval");
        Due(a, 650); a.Pump(); a.Pump(); a.Pump(); Check(a.storageContainer.container.count == 10, "newborns breed next interval");
        a = Tank(2, 2); Due(a); a.Pump(); Check(a.storageContainer.container.GetCount(TechType.Peeper) == 3 && a.storageContainer.container.GetCount(TechType.Boomerang) == 2, "species stagger independently");
        Due(a, 100); a.Pump(); Check(a.storageContainer.container.GetCount(TechType.Boomerang) == 3, "second species breeds at its offset");
        a = Tank(4); a.storageContainer.container.Capacity = 5; Due(a); a.Pump(); Check(a.storageContainer.container.count == 5, "batch stops at capacity");
        a = Tank(2); Due(a); a.storageContainer.container.Capacity = 2; a.Pump(); Check(a.storageContainer.container.count == 2, "capacity rechecked after async load");
        a = Tank(); Due(a); a.storageContainer.container.RemoveOne(TechType.Peeper); a.Pump(); Check(a.storageContainer.container.count == 1, "removed parent cancels birth");
        a = Tank(); Due(a); Enabled(false); a.Pump(); Check(a.storageContainer.container.count == 2, "runtime disable cancels pending birth");
        Call("Tick", a); Enabled(true); Due(a, 51); Due(a, 650); a.Pump(); Check(a.storageContainer.container.count == 3, "runtime re-enable resumes");
        a = Tank(); Due(a); Call("Clear", a); a.isActiveAndEnabled = false; a.Pump(); Check(a.storageContainer.container.count == 2, "unloaded tank cancels birth");
        a = Tank(); a.trackObjects = new UnityEngine.GameObject[2]; Due(a); Check(a.routines.Count == 0, "visual track limit respected");
#if BELOWZERO
        // Verified in the installed Seatruck Aquarium Module prefab: left/right
        // each have an enabled Aquarium, separate collector storage and 8 tracks.
        var left = Tank(1); left.trackObjects = new UnityEngine.GameObject[8];
        var right = Tank(1); right.trackObjects = new UnityEngine.GameObject[8];
        Due(left); Due(right);
        Check(left.routines.Count == 0 && right.routines.Count == 0, "Seatruck fish on opposite sides do not form a pair");
        left = Tank(2); left.trackObjects = new UnityEngine.GameObject[8];
        right = Tank(2); right.trackObjects = new UnityEngine.GameObject[8];
        Due(left); Due(right); left.Pump(); right.Pump();
        Check(left.storageContainer.container.count == 3 && right.storageContainer.container.count == 3,
            "both loaded Seatruck tanks breed independently");
        left = Tank(6); left.trackObjects = new UnityEngine.GameObject[8];
        Due(left); left.Pump(); left.Pump();
        Check(left.storageContainer.container.count == 8 && left.routines.Count == 0, "Seatruck births stop at eight visual slots");
        Due(left, 650);
        Check(left.routines.Count == 0, "full Seatruck tank cannot start another batch");
#endif
        a = Tank(); Due(a); a.storageContainer.container.Reject = true; int destroyed = UnityEngine.Object.Destroyed; a.Pump();
        Check(a.storageContainer.container.count == 2 && UnityEngine.Object.Destroyed == destroyed + 1, "rejected fish cleaned up");
        a = Tank(); Due(a); CraftData.Missing = true; a.Pump(); Check(a.storageContainer.container.count == 2, "missing prefab handled");
        a = Tank(); Due(a); CraftData.Invalid = true; destroyed = UnityEngine.Object.Destroyed; a.Pump();
        Check(UnityEngine.Object.Destroyed == destroyed + 1, "invalid aquarium prefab cleaned up");
        a = Tank(0); Due(a); Check(a.routines.Count == 0, "empty tank safe");
        a = Tank(); Due(a, 4000); a.Pump(); Check(a.storageContainer.container.count == 3, "time jumps produce one batch, no backlog");
        a = Tank(); Due(a);
        InferiusQoL.Config.InferiusConfig.Instance.AquariumBreedingMinutes = 20;
        a.Pump(); Check(a.storageContainer.container.count == 2, "interval change cancels old pending birth");
        Due(a, 51); Due(a, 99); Check(a.routines.Count == 0, "runtime interval change reschedules");
        Due(a, 100); a.Pump(); Check(a.storageContainer.container.count == 3, "new interval applied without reload");
        Due(a, 1299); Check(a.routines.Count == 0, "one-day interval is not old half-day interval");
        Due(a, 1300); a.Pump(); Check(a.storageContainer.container.count == 4, "one-day interval repeats correctly");
        InferiusQoL.Config.InferiusConfig.Instance.AquariumBreedingMinutes = 0;
        Check((double)Call("NextBreedTime", TechType.Peeper, 1d) == 25, "invalid low config clamps to five minutes");
        InferiusQoL.Config.InferiusConfig.Instance.AquariumBreedingMinutes = int.MaxValue;
        Check((double)Call("NextBreedTime", TechType.Peeper, 1d) == 500, "invalid high config clamps to 100 minutes");
        a = Tank(); BepInEx.Bootstrap.Chainloader.PluginInfos.Add("telmo.subnautica.aquariumbreedingbepinex", new object()); Call("Init"); Due(a);
        Check(a.routines.Count == 0, "standalone takes precedence");
        BepInEx.Bootstrap.Chainloader.PluginInfos.Clear(); Call("Init");
        return "Aquarium breeding: all behavior checks passed.";
    }
}
'@
$defines = if ($BelowZero) { '/define:BELOWZERO' } else { '/define:SUBNAUTICA' }
Add-Type -TypeDefinition ($stubs + "`n" + $source) -CompilerOptions @($defines, '/nullable:annotations') -WarningAction SilentlyContinue
[AquariumTests]::Run()
