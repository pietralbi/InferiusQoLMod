#if BELOWZERO
namespace InferiusQoL.Features.SeatruckCharging;

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

// SlotExtender replaces SeaTruckUpgrades.slotIDs via reflection. Existing
// instances can retain shorter arrays, and Mono may fold reads of the readonly
// field in methods compiled at different times. Use a mutable snapshot in all
// game methods and reconcile the instance data without recreating Equipment.
internal static class SeatruckSlotCompatibility
{
    private static readonly FieldInfo GameSlotIDs = AccessTools.Field(typeof(SeaTruckUpgrades), "slotIDs");
    internal static string[] SlotIDs = (string[])GameSlotIDs.GetValue(null);

    internal static void Synchronize(SeaTruckUpgrades upgrades)
    {
        SlotIDs = (string[])GameSlotIDs.GetValue(null);
        int count = SlotIDs.Length;
        Grow(ref upgrades.quickSlotTimeUsed, count);
        Grow(ref upgrades.quickSlotCooldown, count);
        Grow(ref upgrades.quickSlotCharge, count);

        if (upgrades.slotIndexes == null)
            upgrades.slotIndexes = new Dictionary<string, int>();
        for (int i = 0; i < count; i++)
            upgrades.slotIndexes[SlotIDs[i]] = i;
        // Never add equipment slots here. RestoreEquipment rebuilds them one
        // by one and raises equip events in the middle of that loop. Adding
        // later slots from an event makes its next AddSlot fail, skipping the
        // saved item. Native UnlockDefaultModuleSlots adds defaults after load.
    }

    private static void Grow(ref float[] values, int count)
    {
        if (values == null || values.Length < count)
            Array.Resize(ref values, count);
    }

    internal static void RefreshDepth(SeaTruckUpgrades upgrades)
    {
        if (upgrades.modules == null || upgrades.crushDamage == null)
            return;

        float depth = 0f;
        var equipment = upgrades.modules.GetEquipment();
        while (equipment.MoveNext())
        {
            var pickup = equipment.Current.Value?.item;
            if (pickup != null
                && SeaTruckUpgrades.crushDepths.TryGetValue(pickup.GetTechType(), out float candidate))
                depth = Math.Max(depth, candidate);
        }
        if (upgrades.crushDamage.extraCrushDepth != depth)
            upgrades.crushDamage.SetExtraCrushDepth(depth);
    }

    internal static int RecoverOrphanedModules(SeaTruckUpgrades upgrades)
    {
        if (upgrades.modules == null || upgrades.modulesRoot == null)
            return 0;

        // Inspect components without StorageHelper.ScanItems: that helper creates
        // new InventoryItems, which detach already equipped pickups from their
        // containers. Only wrap a verified unbound candidate when it has no wrapper.
        var equipped = new HashSet<Pickupable>();
        var equippedTypes = new HashSet<TechType>();
        var emptySlots = new HashSet<string>();
        var equipment = upgrades.modules.GetEquipment();
        while (equipment.MoveNext())
        {
            if (equipment.Current.Value == null)
                emptySlots.Add(equipment.Current.Key);
            var pickup = equipment.Current.Value?.item;
            if (pickup != null)
            {
                equipped.Add(pickup);
                equippedTypes.Add(pickup.GetTechType());
            }
        }

        var candidates = new List<Pickupable>();
        var root = upgrades.modulesRoot.transform;
        for (int i = 0; i < root.childCount; i++)
        {
            var pickup = root.GetChild(i).GetComponent<Pickupable>();
            if (pickup != null && !equipped.Contains(pickup))
                candidates.Add(pickup);
        }
        int recovered = 0;
        foreach (var pickup in candidates)
        {
            var tech = pickup.GetTechType();
            if (equippedTypes.Contains(tech) || upgrades.modules.GetCount(tech) > 0
                || !Equipment.IsCompatible(TechData.GetEquipmentType(tech), EquipmentType.SeaTruckModule))
                continue;

            var item = pickup.inventoryItem;
            if (item != null && item.container != null)
                continue;

            // GetFreeSlot treats ignoreForSorting items as free; recovery must
            // require a genuinely empty slot and preserve every occupied slot.
            foreach (var slot in SlotIDs)
            {
                if (!emptySlots.Contains(slot) || upgrades.modules.GetItemInSlot(slot) != null)
                    continue;
                if (upgrades.modules.AddItem(slot, item ?? new InventoryItem(pickup)))
                {
                    equippedTypes.Add(tech);
                    emptySlots.Remove(slot);
                    recovered++;
                    Plugin.Logger.LogWarning($"[Seatruck] Reattached existing unassigned module {tech} to empty slot {slot}.");
                }
                break;
            }
        }
        return recovered;
    }

    [HarmonyPatch]
    private static class SlotReadsPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            // Include explicit IQuickSlots implementations, not the static
            // constructor that initializes the game's readonly field.
            foreach (var method in typeof(SeaTruckUpgrades).GetMethods(
                         BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (method.GetMethodBody() == null)
                    continue;
                foreach (var instruction in PatchProcessor.GetOriginalInstructions(method))
                {
                    if (instruction.opcode == OpCodes.Ldsfld && Equals(instruction.operand, GameSlotIDs))
                    {
                        yield return method;
                        break;
                    }
                }
            }
        }

        internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var replacement = AccessTools.Field(typeof(SeatruckSlotCompatibility), nameof(SlotIDs));
            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Ldsfld && Equals(instruction.operand, GameSlotIDs))
                    instruction.operand = replacement;
                yield return instruction;
            }
        }
    }

    [HarmonyPatch]
    private static class LifecyclePatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(SeaTruckUpgrades), "LazyInitialize");
            yield return AccessTools.Method(typeof(SeaTruckUpgrades), "Start");
        }

        private static void Postfix(SeaTruckUpgrades __instance)
        {
            Synchronize(__instance);
            RefreshDepth(__instance);
        }
    }

    [HarmonyPatch(typeof(SeaTruckUpgrades), "OnProtoDeserializeObjectTree")]
    private static class LoadPatch
    {
        private static void Postfix(SeaTruckUpgrades __instance)
        {
            // Native restoration and UnlockDefaultModuleSlots have finished.
            Synchronize(__instance);
            RecoverOrphanedModules(__instance);
            RefreshDepth(__instance);
        }
    }

    [HarmonyPatch(typeof(SeaTruckUpgrades), "OnPilotBegin")]
    private static class PilotPatch
    {
        private static void Prefix(SeaTruckUpgrades __instance)
        {
            Synchronize(__instance);
            RefreshDepth(__instance);
        }
    }

    [HarmonyPatch(typeof(SeaTruckUpgrades), "UpgradeModuleChanged")]
    private static class EquipmentChangePatch
    {
        private static void Prefix(SeaTruckUpgrades __instance) => Synchronize(__instance);

        private static void Postfix(SeaTruckUpgrades __instance, TechType techType)
        {
            if (SeaTruckUpgrades.crushDepths.ContainsKey(techType))
                RefreshDepth(__instance);
        }
    }

    [HarmonyPatch(typeof(SeaTruckUpgrades), "IQuickSlots.GetSlotProgress")]
    private static class ProgressPatch
    {
        private static bool Prefix(SeaTruckUpgrades __instance, int slotID, ref float __result)
        {
            // Also tolerate a stale HUD icon while the target is changing.
            if (slotID < 0 || slotID >= SlotIDs.Length)
            {
                __result = 1f;
                return false;
            }
            if (__instance.quickSlotCooldown == null || __instance.quickSlotCooldown.Length < SlotIDs.Length
                || __instance.quickSlotTimeUsed == null || __instance.quickSlotTimeUsed.Length < SlotIDs.Length
                || __instance.quickSlotCharge == null || __instance.quickSlotCharge.Length < SlotIDs.Length)
                Synchronize(__instance);
            return true;
        }
    }
}
#endif
