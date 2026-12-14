using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
namespace InferiusQoL.Localization {
    public static class L { public static string Get(string key, params object[] args) => key; }
}
namespace BepInEx.Bootstrap {
    public static class Chainloader { public static Dictionary<string, object> PluginInfos = new Dictionary<string, object>(); }
}
namespace HarmonyLib {
    public class HarmonyPatch : Attribute { public HarmonyPatch(Type type, string method) {} }
    public class CodeInstruction {
        public System.Reflection.Emit.OpCode opcode; public object operand;
        public CodeInstruction(System.Reflection.Emit.OpCode op, object value = null) { opcode = op; operand = value; }
    }
    public static class AccessTools {
        public static System.Reflection.MethodInfo Method(Type type, string name) => type.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance);
    }
}
namespace InferiusQoL.Config {
    public class InferiusConfig {
        public static InferiusConfig Instance = new InferiusConfig();
        public bool DynamicScannerBlipsEnabled = true;
        public bool MobileResourceScannerEnabled = true;
        public int MobileResourceScannerHighlightLingerSeconds = 90;
        public int MobileResourceScannerIntervalSeconds = 10, MobileResourceScannerModuleIntervalSeconds = 10;
        public int MobileResourceScannerRangeMeters = 250, MobileResourceScannerModuleRangeMeters = 500;
        public int MobileResourceScannerMaxTargets = 100;
        public int MobileResourceScannerEnergyUsePercent = 100, MobileResourceScannerModuleEnergyUsePercent = 100;
    }
}
namespace UnityEngine {
    public struct Vector3 {
        public float x, y, z;
        public Vector3(float a, float b, float c) { x = a; y = b; z = c; }
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x-b.x, a.y-b.y, a.z-b.z);
        public static Vector3 operator *(Vector3 a, float b) => new Vector3(a.x*b, a.y*b, a.z*b);
        public static float Dot(Vector3 a, Vector3 b) => a.x*b.x + a.y*b.y + a.z*b.z;
        public static float Distance(Vector3 a, Vector3 b) => (float)Math.Sqrt(Dot(a-b, a-b));
    }
    public class Transform { public Vector3 position, forward = new Vector3(0, 0, 1), localScale; }
    public class CanvasRenderer { public float alpha; public void SetAlpha(float v) { alpha = v; } }
    public class GameObject {
        public bool activeSelf;
        public void SetActive(bool value) { activeSelf = value; }
        public CanvasRenderer renderer = new CanvasRenderer();
        public int ComponentLookups;
        public T GetComponent<T>() where T : class { ComponentLookups++; return renderer as T; }
    }
    public static class Mathf {
        public static int RoundToInt(float v) => (int)Math.Round(v);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));
    }
    public static class Time { public static int frameCount; public static float time; }
}
public class Camera { public Transform transform = new Transform(); }
public static class MainCamera { public static Camera camera = new Camera(); }
public enum TechType { None, Titanium, Copper, MapRoomHUDChip }
public static class TechTypeExtensions { public static string AsString(this TechType t, bool unused) => t.ToString(); }
public class Language {
    public static Language main = new Language();
    public string CurrentLanguage = "English", MeterSuffix = "m", Titanium = "Titanium";
    public int Lookups;
    public string GetCurrentLanguage() => CurrentLanguage;
    public void NotifyLanguageChanged() {}
    public string Get(string s) { Lookups++; return s == "MeterSuffix" ? MeterSuffix : s == "Titanium" ? Titanium : s; }
    public string Get(TechType t) => Get(t.ToString());
}
public class Text {
    public float alpha; public string value;
    public string text { get => value; set => this.value = value; }
    public int SetTextCalls;
    public void SetAlpha(float a) { alpha = a; }
    public void SetText(string s, bool unused) { value = s; SetTextCalls++; }
}
namespace TMPro { public class TextMeshProUGUI : Text {} }
public class uGUI_ResourceTracker {
    public class Blip { public Transform rect = new Transform(); public GameObject gameObject = new GameObject(); public TMPro.TextMeshProUGUI text = new TMPro.TextMeshProUGUI(); }
    public class Node : ResourceTrackerDatabase.ResourceInfo {}
    public bool visible = true, showGUI = true;
    public bool showAll, gatherNextTick;
    public GameObject mainCanvas = new GameObject();
    public List<TechType> techTypes = new List<TechType>();
    public HashSet<ResourceTrackerDatabase.ResourceInfo> nodes = new HashSet<ResourceTrackerDatabase.ResourceInfo>();
    public List<Blip> blips = new List<Blip>();
    public int Cancels, Schedules;
    public float ScheduledInterval;
    public void CancelInvoke(string name) { Cancels++; }
    public void InvokeRepeating(string name, float delay, float interval) { Schedules++; ScheduledInterval = interval; }
    public void OnResourceRemoved(ResourceTrackerDatabase.ResourceInfo info) {}
}
public static class ResourceTrackerDatabase {
    public class ResourceInfo { public Vector3 position; public TechType techType = TechType.Titanium; public string uniqueId; }
    public static List<ResourceInfo> Available = new List<ResourceInfo>();
    public static int Scans;
    public static void GetNodes(Vector3 position, int range, TechType type, List<ResourceInfo> buffer) {
        Scans++;
        foreach (var node in Available) if (node.techType == type && Vector3.Distance(position, node.position) <= range) buffer.Add(node);
    }
}
public class Player { public static Player main = new Player(); public bool cinematicModeActive; }
public class uGUI_CameraDrone { public static uGUI_CameraDrone main = new uGUI_CameraDrone(); public Camera GetCamera() => null; }
public class Equipment { public int Count; public int GetCount(TechType type) => Count; }
public class Inventory { public static Inventory main = new Inventory(); public Equipment equipment = new Equipment(); }
public static class ErrorMessage { public static void AddWarning(string value) {} }
public class EnergyMixin {
    public float charge = 1000, Drawn; public int Calls;
    public bool ConsumeEnergy(float amount) { Calls++; if (charge < amount) return false; charge -= amount; Drawn += amount; return true; }
}
public class ScannerTool { public float powerConsumption = .3f; public EnergyMixin energyMixin = new EnergyMixin(); }
public enum SliderLabelMode { Unused0, Unused1, Unused2, Original }
public class uGUI_TabbedControlsPanel {}
public class uGUI_OptionsPanel {
    public List<float[]> sliders = new List<float[]>(); public bool distance;
    public void AddHeading(int index, string label) {}
    public void AddSliderOption(int index, string label, float value, float min, float max, float reset, float step, Action<float> callback, SliderLabelMode mode, string format, string tooltip) {
        sliders.Add(new[] { value, min, max, reset, step });
    }
    public void AddToggleOption(int index, string label, bool value, Action<bool> callback, string tooltip) { distance = value; }
}
public class GameSettings {
    public interface ISerializer { float Serialize(string key, float value); bool Serialize(string key, bool value); }
}
public class BlipSettings : GameSettings.ISerializer {
    public Dictionary<string, object> values = new Dictionary<string, object>();
    public bool reading;
    public float Serialize(string key, float v) { if (reading) return (float)values[key]; values[key] = v; return v; }
    public bool Serialize(string key, bool v) { if (reading) return (bool)values[key]; values[key] = v; return v; }
}

