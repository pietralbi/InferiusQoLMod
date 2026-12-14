# Exercise the production storage discovery/count/consume paths without a game.
# Run in a fresh pwsh process.
param([ValidateSet('BelowZero', 'Subnautica')][string]$Game = 'BelowZero')
$ErrorActionPreference = 'Stop'
$source = Get-Content (Join-Path $PSScriptRoot '../InferiusQoL/Features/AutoCraft/ClosestItemContainers.cs') -Raw
$start = $source.IndexOf('public static class ClosestItemContainers')
$end = $source.IndexOf('    public static bool AddItem(')
$consume = $source.IndexOf('    public static bool DestroyItem(')
if ($start -lt 0 -or $end -lt 0 -or $consume -lt 0) { throw 'Production storage methods not found' }
$production = $source.Substring($start, $end - $start) + $source.Substring($consume)
$stubs = @'
#nullable enable annotations
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using InferiusQoL.Logging;
namespace UnityEngine {
    public class Object {
        public static readonly List<Object> Scene = new List<Object>();
        public static T[] FindObjectsOfType<T>() => Scene.OfType<T>().ToArray();
    }
    public struct Vector3 {
        public float x;
        public float sqrMagnitude => x * x;
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3 { x = a.x - b.x };
    }
    public class Transform { public Vector3 position; }
    public class Component : Object {
        public Component parent;
        public readonly Transform transform = new Transform();
        public T GetComponent<T>() where T : class => this as T;
        public T GetComponentInParent<T>() where T : class => this as T ?? parent?.GetComponentInParent<T>();
        public T[] GetComponentsInChildren<T>() where T : Component => Scene.OfType<T>().Where(c => c == this || IsChild(c)).ToArray();
        private bool IsChild(Component c) => c.parent != null && (c.parent == this || IsChild(c.parent));
        public float GetDistanceTo(Vector3 p) => 0;
    }
    public static class Time { public static float unscaledTime = 1; }
}
namespace InferiusQoL.Logging {
    public enum Category { AutoCraft }
    public static class QoLLog {
        public static void Trace(Category c, string s) { }
        public static void Debug(Category c, string s) { }
    }
}
public enum TechType { Fish }
public enum NeighboringStorage { Off, Inside, Range100 }
public static class AutoCraftSettings {
    public static NeighboringStorage UseStorage;
    public static float RangeMeters = 100, RangeMetersSquared = 10000;
}
public static class AutoCraftHelpers {
    public static Transform SearchOriginTransform = new Transform();
    public static Vector3 SearchOriginPosition => SearchOriginTransform.position;
}
public class ItemsContainer {
    public int containerType, Count;
    public Transform tr = new Transform();
    public int GetCount(TechType t) => Count;
    public bool DestroyItem(TechType t) { if (Count == 0) return false; Count--; return true; }
}
public class StorageContainer : Component {
    public ItemsContainer container = new ItemsContainer();
    public string storageLabel;
}
public class Constructable : Component { public bool constructed; }
public class LiveMixin { public bool IsAlive() => true; }
public class Vehicle : Component { public LiveMixin liveMixin = new LiveMixin(); }
public class Exosuit : Vehicle { }
#if BELOWZERO
public class SeaTruckSegment : Component { }
#endif
public class SubRoot : Component { public bool isCyclops; }
public class Interior : Component { public Component GetGameObject() => this; }
public class EscapePod : Component { public static EscapePod main; }
public class Player {
    public static Player main = new Player();
    public Interior currentInterior;
    public EscapePod currentEscapePod;
    public SubRoot currentSub;
    public bool IsInside() => true;
    public bool IsInSub() => currentSub != null;
}
public class Inventory {
    public static Inventory main = new Inventory();
    public ItemsContainer container = new ItemsContainer();
}
public static class AutoCraftStorageTests {
    private static int checks;
    private static void Check(bool ok, string message) { checks++; if (!ok) throw new System.Exception(message); }
    private static StorageContainer Storage(Component parent, int count, string label = null) {
        var s = new StorageContainer { parent = parent, storageLabel = label };
        s.container.Count = count; Object.Scene.Add(s); return s;
    }
    public static string Run() {
        var baseRoot = new SubRoot(); Object.Scene.Add(baseRoot);
        Player.main.currentSub = baseRoot;
        var locker = Storage(baseRoot, 2);
        // Model the dock hierarchy, including intermediate objects beneath each vehicle.
#if BELOWZERO
        var truck = new SeaTruckSegment { parent = baseRoot }; Object.Scene.Add(truck);
        var aquarium = Storage(new Component { parent = truck }, 10, "Fish");
        var truckLocker = Storage(truck, 20);
#endif
        var prawn = new Exosuit { parent = baseRoot }; Object.Scene.Add(prawn);
        var prawnStorage = Storage(new Component { parent = prawn }, 30);
        Inventory.main.container.Count = 1;
        foreach (var mode in new[] { NeighboringStorage.Inside, NeighboringStorage.Range100 }) {
            AutoCraftSettings.UseStorage = mode; Time.unscaledTime++;
            Check(ClosestItemContainers.Containers.Length == 2, mode + ": only player and base locker");
            Check(ClosestItemContainers.GetPickupCount(TechType.Fish) == 3, mode + ": vehicle fish must not count");
            Check(!ClosestItemContainers.DestroyItem(TechType.Fish, 4), mode + ": cannot consume vehicle fish");
            Check(prawnStorage.container.Count == 30,
                mode + ": vehicle inventories must remain untouched");
#if BELOWZERO
            Check(aquarium.container.Count == 10 && truckLocker.container.Count == 20,
                mode + ": Seatruck inventories must remain untouched");
#endif
            locker.container.Count = 2; Inventory.main.container.Count = 1;
        }
#if BELOWZERO
        Player.main.currentInterior = new Interior();
        var pod = Storage(Player.main.currentInterior, 4);
#else
        Player.main.currentEscapePod = EscapePod.main = new EscapePod();
        var pod = Storage(Player.main.currentEscapePod, 4);
#endif
        AutoCraftSettings.UseStorage = NeighboringStorage.Inside; Time.unscaledTime++;
        Check(ClosestItemContainers.GetPickupCount(TechType.Fish) == 5, "Drop-pod storage remains available");
        AutoCraftSettings.UseStorage = NeighboringStorage.Off; Time.unscaledTime++;
        Check(ClosestItemContainers.Containers.Length == 1, "Storage off retains player inventory only");
#if SUBNAUTICA
        Object.Scene.Clear(); EscapePod.main = null; Player.main.currentEscapePod = null;
        var cyclops = new SubRoot { isCyclops = true }; Object.Scene.Add(cyclops);
        Player.main.currentSub = cyclops;
        var builtInLocker = Storage(new Component { parent = cyclops }, 4);
        var builtLocker = Storage(new Component { parent = cyclops }, 6);
        var dockedPrawn = new Exosuit { parent = cyclops }; Object.Scene.Add(dockedPrawn);
        var dockedStorage = Storage(new Component { parent = dockedPrawn }, 30);
        // Crafting origin is the fabricator mounted inside the Cyclops.
        var fabricator = new Component { parent = cyclops };
        AutoCraftHelpers.SearchOriginTransform = fabricator.transform;
        foreach (var mode in new[] { NeighboringStorage.Inside, NeighboringStorage.Range100 }) {
            builtInLocker.container.Count = 4; builtLocker.container.Count = 6;
            Inventory.main.container.Count = 1;
            AutoCraftSettings.UseStorage = mode; Time.unscaledTime++;
            var containers = ClosestItemContainers.Containers;
            Check(containers.Length == 3 && containers.Contains(builtInLocker.container)
                && containers.Contains(builtLocker.container) && containers.Contains(Inventory.main.container),
                mode + ": Cyclops fabricator sees built-in/built lockers and player inventory");
            Check(ClosestItemContainers.GetPickupCount(TechType.Fish) == 11,
                mode + ": Cyclops local resources counted");
            Check(ClosestItemContainers.DestroyItem(TechType.Fish, 11),
                mode + ": crafting can consume all Cyclops local resources");
            Check(builtInLocker.container.Count == 0 && builtLocker.container.Count == 0
                && Inventory.main.container.Count == 0, mode + ": local ingredients consumed");
            Check(!ClosestItemContainers.DestroyItem(TechType.Fish),
                mode + ": docked Prawn cannot supply missing Cyclops ingredients");
            Check(dockedStorage.container.Count == 30, mode + ": docked Prawn contents preserved");
        }
#endif
        return checks + " auto-craft storage checks passed";
    }
}
'@
Add-Type -TypeDefinition ($stubs + $production) -CompilerOptions ('/define:' + $Game.ToUpperInvariant()) -WarningAction SilentlyContinue
[AutoCraftStorageTests]::Run()
