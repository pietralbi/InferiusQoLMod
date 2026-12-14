# Run with pwsh -File tests/SeatruckCharging.Tests.ps1. No game process required.
# Compile the actual charging behaviour with small game/Unity substitutes so the
# equipment lifecycle and energy delivery are tested as well as the response curves.
$ErrorActionPreference = 'Stop'
$chargingSource = Get-Content (Join-Path $PSScriptRoot '../InferiusQoL/Features/SeatruckCharging/SeatruckChargingBehaviour.cs') -Raw
$chargingSource = $chargingSource.Replace('namespace InferiusQoL.Features.SeatruckCharging;', 'namespace InferiusQoL.Features.SeatruckCharging {')
$chargingSource += "`n}"
$stubs = @'
using System;
using System.Reflection;
namespace UnityEngine {
    public class MonoBehaviour {
        public SeaTruckUpgrades Owner;
        public T GetComponent<T>() where T : class => Owner as T;
    }
    public class GameObject {
        public int Adds;
        public T AddComponent<T>() where T : new() { Adds++; return new T(); }
    }
    public class Transform { public Vector3 position; }
    public struct Vector3 { public float y; }
    public static class Time { public static float fixedDeltaTime = .02f; }
    public static class Mathf {
        public static float Clamp01(float x) => Math.Max(0f, Math.Min(1f, x));
        public static int Clamp(int x, int min, int max) => Math.Max(min, Math.Min(max, x));
    }
}
namespace HarmonyLib {
    public class HarmonyPatch : Attribute { public HarmonyPatch(Type type, string method) {} }
}
public enum TechType { None, Solar, Thermal }
public class Equipment {
    public int Solar, Thermal;
    public int GetCount(TechType type) => type == TechType.Solar ? Solar : Thermal;
}
public class PowerRelay { public float Stored; }
public static class PowerSystem {
    public static void AddEnergy(PowerRelay relay, float amount, out float stored) {
        relay.Stored += amount; stored = amount;
    }
}
public class SeaTruckUpgrades {
    public Equipment modules = new Equipment();
    public PowerRelay relay = new PowerRelay();
    public UnityEngine.Transform transform = new UnityEngine.Transform();
    public UnityEngine.GameObject gameObject = new UnityEngine.GameObject();
    public T GetComponent<T>() where T : class => null;
    public void Start() {}
}
public class DayNightCycle {
    public static DayNightCycle main = new DayNightCycle();
    public float Light = 1;
    public float GetLocalLightScalar() => Light;
}
public class WaterTemperatureSimulation {
    public static WaterTemperatureSimulation main = new WaterTemperatureSimulation();
    public float Temperature = 70;
    public float GetTemperature(UnityEngine.Vector3 position) => Temperature;
}
namespace InferiusQoL.Config {
    public class InferiusConfig {
        public static InferiusConfig Instance = new InferiusConfig();
        public bool SeatruckSolarChargingEnabled = true, SeatruckThermalChargingEnabled = true;
        public int SeatruckSolarChargePercent = 100, SeatruckThermalChargePercent = 100;
    }
}
namespace InferiusQoL.Features.SeatruckCharging {
    internal static class SeatruckChargingModules {
        internal static TechType SolarTechType = TechType.Solar, ThermalTechType = TechType.Thermal;
    }
    public static class ChargingTests {
        private static int assertions;
        private static void Equal(float expected, float actual) {
            assertions++;
            if (Math.Abs(expected - actual) > .0001f)
                throw new Exception($"Assertion {assertions}: expected {expected}, got {actual}");
        }
        public static int Run() {
            Equal(1, SeatruckChargingBehaviour.SolarFactor(0, 1));
            Equal(.5f, SeatruckChargingBehaviour.SolarFactor(-100, 1));
            Equal(0, SeatruckChargingBehaviour.SolarFactor(-200, 1));
            Equal(0, SeatruckChargingBehaviour.SolarFactor(-500, 1));
            Equal(0, SeatruckChargingBehaviour.SolarFactor(0, 0));
            Equal(1, SeatruckChargingBehaviour.SolarFactor(50, 2));
            Equal(0, SeatruckChargingBehaviour.ThermalRate(20));
            Equal(0, SeatruckChargingBehaviour.ThermalRate(30));
            // Independent samples of the installed Cyclops curve, scaled by 1/3.
            Equal(.02730625f, SeatruckChargingBehaviour.ThermalRate(35));
            Equal(.08254217f, SeatruckChargingBehaviour.ThermalRate(40));
            Equal(.161569f, SeatruckChargingBehaviour.ThermalRate(45));
            Equal(.26024650f, SeatruckChargingBehaviour.ThermalRate(50));
            Equal(.37443666f, SeatruckChargingBehaviour.ThermalRate(55));
            Equal(.5f, SeatruckChargingBehaviour.ThermalRate(60));
            Equal(.5f, SeatruckChargingBehaviour.ThermalRate(100));
            var truck = new SeaTruckUpgrades();
            var behaviour = new SeatruckChargingBehaviour { Owner = truck };
            typeof(SeatruckChargingBehaviour).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(behaviour, null);
            var tick = typeof(SeatruckChargingBehaviour).GetMethod("FixedUpdate", BindingFlags.NonPublic | BindingFlags.Instance);
            Action step = () => tick.Invoke(behaviour, null);
            step(); Equal(0, truck.relay.Stored);
            // Equipment loaded after Start is observed without an equip callback.
            truck.modules.Solar = 1;
            step(); Equal(.02f, truck.relay.Stored);
            truck.modules.Solar = 4;
            step(); Equal(.04f, truck.relay.Stored); // No duplicate stacking.
            truck.modules.Thermal = 1;
            step(); Equal(.07f, truck.relay.Stored); // Different types combine.
            truck.modules.Solar = truck.modules.Thermal = 0;
            step(); Equal(.07f, truck.relay.Stored); // Removal stops immediately.
            truck.modules.Solar = truck.modules.Thermal = 1;
            var cfg = InferiusQoL.Config.InferiusConfig.Instance;
            cfg.SeatruckSolarChargingEnabled = cfg.SeatruckThermalChargingEnabled = false;
            step(); Equal(.07f, truck.relay.Stored);
            cfg.SeatruckSolarChargingEnabled = true;
            cfg.SeatruckSolarChargePercent = 1000;
            step(); Equal(.11f, truck.relay.Stored); // Config capped at 200%.
            cfg.SeatruckSolarChargePercent = -100;
            step(); Equal(.11f, truck.relay.Stored);
            cfg.SeatruckSolarChargePercent = 100;
            UnityEngine.Time.fixedDeltaTime = 0;
            step(); Equal(.11f, truck.relay.Stored);
            UnityEngine.Time.fixedDeltaTime = .04f;
            step(); Equal(.15f, truck.relay.Stored); // Proportional to elapsed time.
            cfg.SeatruckSolarChargingEnabled = false;
            cfg.SeatruckThermalChargingEnabled = true;
            cfg.SeatruckThermalChargePercent = 200;
            truck.modules.Thermal = 4;
            step(); Equal(.19f, truck.relay.Stored); // Thermal scales, never stacks.
            cfg.SeatruckThermalChargePercent = -100;
            step(); Equal(.19f, truck.relay.Stored);
            DayNightCycle.main = null;
            cfg.SeatruckThermalChargingEnabled = true;
            WaterTemperatureSimulation.main = null;
            step(); Equal(.19f, truck.relay.Stored); // Scene services unavailable.
            truck.modules = null; step();
            truck.modules = new Equipment { Solar = 1 }; truck.relay = null; step();
            return assertions;
        }
    }
}
'@
Add-Type -TypeDefinition ($stubs + "`n" + $chargingSource) -CompilerOptions '/define:BELOWZERO', '/nullable:annotations'
$assertions = [InferiusQoL.Features.SeatruckCharging.ChargingTests]::Run()
Write-Output "Seatruck charging: $assertions assertions passed (source behaviour with game substitutes)."
