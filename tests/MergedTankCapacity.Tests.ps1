param([switch]$BelowZero)
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '../InferiusQoL'
$source = Get-Content (Join-Path $root 'Features/TankWelder/MergedTankCapacity.cs') -Raw
$source = $source.Replace('namespace InferiusQoL.Features.TankWelder;', 'namespace InferiusQoL.Features.TankWelder {') + "`n}"
$items = Get-Content (Join-Path $root 'Features/TankWelder/TankWelderItems.cs') -Raw
$tiers = [regex]::Match($items, '(?s)public enum MergedTankTier\s*\{.*?\}').Value
$stubs = @'
using System;
using InferiusQoL.Config;
using InferiusQoL.Features.TankWelder;
public enum TechType { None, VanillaTank, T1, T2, T3, T4 }
public class Pickupable { public TechType Type; public TechType GetTechType() => Type; }
public class Oxygen {
    public float oxygenCapacity, oxygenAvailable, RegisteredCapacity;
    public bool isPlayer;
    public Pickupable Pickupable;
    public T GetComponent<T>() where T : class => Pickupable as T;
    public void OnProtoDeserialize() { if (oxygenAvailable < 0) oxygenAvailable = oxygenCapacity; }
    public void OnEquip() { RegisteredCapacity = oxygenCapacity; }
    public int GetSecondsLeft() => oxygenAvailable > .5f ? (int)Math.Round(oxygenAvailable) : 0;
}
namespace UnityEngine {
    public static class Mathf { public static float Min(float a, float b) => Math.Min(a, b); }
    public static class Resources { public static Oxygen[] Loaded = new Oxygen[0]; public static T[] FindObjectsOfTypeAll<T>() => (T[])(object)Loaded; }
}
namespace HarmonyLib {
    public class HarmonyPatch : Attribute { public HarmonyPatch(Type type, string method) {} }
    public class HarmonyPostfix : Attribute {}
    public class HarmonyPrefix : Attribute {}
}
namespace InferiusQoL.Config {
    public class InferiusConfig {
        public static InferiusConfig Instance = new InferiusConfig();
        public bool TankWelderEnabled = true;
        public int TankWelderT1Percent = 75, TankWelderT2Percent = 100, TankWelderT3Percent = 125, TankWelderT4Percent = 125;
        public float TankWelderT1Multiplier => TankWelderT1Percent / 100f;
        public float TankWelderT2Multiplier => TankWelderT2Percent / 100f;
        public float TankWelderT3Multiplier => TankWelderT3Percent / 100f;
        public float TankWelderT4Multiplier => TankWelderT4Percent / 100f;
    }
}
namespace InferiusQoL.Features.TankWelder {
    public static class TankWelderItems {
        public static TechType MergedTankT1 = TechType.T1, MergedTankT2 = TechType.T2, MergedTankT3 = TechType.T3, MergedTankT4 = TechType.T4;
    }
}
'@
$harness = @'
public static class TankCapacityTests {
    private static int assertions;
    private static void Check(bool ok, string message) { assertions++; if (!ok) throw new Exception(message); }
    private static Oxygen Tank(TechType type, float capacity, float available) => new Oxygen { Pickupable = new Pickupable { Type = type }, oxygenCapacity = capacity, oxygenAvailable = available };
    public static string Run() {
        var cfg = InferiusConfig.Instance;
        var old = Tank(TechType.T3, 540, 540);
        old.OnProtoDeserialize(); MergedTankDeserializePatch.Postfix(old);
        Check(old.oxygenCapacity == 450 && old.oxygenAvailable == 450 && old.GetSecondsLeft() == 450, "Screenshot regression: loaded 540 must display 450");
        Check(old.oxygenAvailable + 45 == 495, "Correct player plus tank total");
        var halfUsed = Tank(TechType.T3, 540, 200);
        halfUsed.OnProtoDeserialize(); MergedTankDeserializePatch.Postfix(halfUsed);
        Check(halfUsed.oxygenAvailable == 200 && halfUsed.oxygenCapacity == 450, "Loading cannot refill partial tanks");
        var empty = Tank(TechType.T3, 540, 0);
        MergedTankEquipPatch.Prefix(empty); empty.OnEquip();
        Check(empty.oxygenAvailable == 0 && empty.RegisteredCapacity == 450, "Correct capacity before registering equipped source");
        var sentinel = Tank(TechType.T3, 540, -1);
        MergedTankCapacity.Apply(sentinel, MergedTankTier.T3, cfg);
        Check(sentinel.oxygenAvailable == -1 && sentinel.oxygenCapacity == 450, "Prefab initialization sentinel retained");
        sentinel.OnProtoDeserialize(); MergedTankDeserializePatch.Postfix(sentinel);
        Check(sentinel.oxygenAvailable == 450, "Native initialization fills only current capacity");
        var vanilla = Tank(TechType.VanillaTank, 180, 170);
        var player = Tank(TechType.T3, 45, 40); player.isPlayer = true;
        var detached = new Oxygen { oxygenCapacity = 90, oxygenAvailable = 80 };
        var unequipped = Tank(TechType.T4, 540, 500);
        UnityEngine.Resources.Loaded = new[] { old, halfUsed, empty, vanilla, player, detached, unequipped, null };
        cfg.TankWelderT3Percent = 100; cfg.TankWelderT4Percent = 100;
        MergedTankCapacity.ApplyRuntime(cfg);
        Check(old.oxygenCapacity == 360 && old.oxygenAvailable == 360, "Runtime decrease clamps equipped oxygen");
        Check(unequipped.oxygenCapacity == 360 && unequipped.oxygenAvailable == 360, "Runtime decrease updates unequipped storage tanks");
        Check(halfUsed.oxygenAvailable == 200 && empty.oxygenAvailable == 0, "Runtime change preserves partial and empty supply");
        Check(vanilla.oxygenCapacity == 180 && vanilla.oxygenAvailable == 170, "Vanilla tanks untouched");
        Check(player.oxygenCapacity == 45 && player.oxygenAvailable == 40, "Player oxygen untouched");
        Check(detached.oxygenCapacity == 90 && detached.oxygenAvailable == 80, "Non-pickup oxygen untouched");
        cfg.TankWelderT3Percent = 150;
        MergedTankCapacity.ApplyRuntime(cfg);
        Check(old.oxygenCapacity == 540 && old.oxygenAvailable == 360, "Custom increases honored without free refill");
        cfg.TankWelderEnabled = false;
        cfg.TankWelderT3Percent = 125;
        MergedTankDeserializePatch.Postfix(old); MergedTankEquipPatch.Prefix(old); MergedTankCapacity.ApplyRuntime(cfg);
        Check(old.oxygenCapacity == 540 && old.oxygenAvailable == 360, "Disabled feature preserves saved state");
        Check(MergedTankCapacity.GetTier(TechType.None) == MergedTankTier.None, "Unregistered None is never a merged tank");
        return "PASS: " + assertions + " merged tank lifecycle checks";
    }
}
'@
$target = if ($BelowZero) { 'BELOWZERO' } else { 'SUBNAUTICA' }
Add-Type -TypeDefinition ($stubs + "`n" + $tiers + "`n" + $source + "`n" + $harness) -CompilerOptions @("/define:$target", '/nullable:disable')
[TankCapacityTests]::Run()
# Keep the real settings-save route covered as well as the capacity implementation.
$savePatch = Get-Content (Join-Path $root 'Config/ConfigSavePatch.cs') -Raw
if ($savePatch -notmatch 'MergedTankCapacity\.ApplyRuntime\(singleton\)') { throw 'Settings changes do not update loaded tanks' }
