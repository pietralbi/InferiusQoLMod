namespace InferiusQoL.Features.EasySeeds;

using System;
using System.Collections;
using HarmonyLib;
using InferiusQoL.Config;
using InferiusQoL.Logging;
using UnityEngine;

internal static class EasySeedsFeature
{
    private const float HealthPerHarvestItem = 20f;
    private const string HarvestTextKey = "InferiusQoL.EasySeeds.Harvest";
    private const string HarvestSeedsTextKey = "InferiusQoL.EasySeeds.HarvestSeeds";
    private const string HarvestPlantTextKey = "InferiusQoL.EasySeeds.HarvestPlant";

    private static InferiusConfig Config => InferiusConfig.Instance;
    private static bool Enabled => Config.EasySeedsEnabled && EasySeedsInput.IsAvailable;

    private enum HarvestAction
    {
        Generic,
        Seeds,
        Plant,
    }

    internal static void OnPlantHover(MonoBehaviour target, GUIHand hand)
    {
        if (!Enabled || target == null || HandReticle.main == null)
            return;

        if (Config.EasySeedsRequireEmptyHands && !HasEmptyHands())
            return;

        if (!TryGetHarvestSource(target, out var source, out var action))
            return;

        AppendHarvestHint(action);

        if (!IsHarvestHotkeyDown())
            return;

        ConsumeMatchingHandInput(hand);
        Harvest(source);
        GameInput.ClearInput();
    }

    private static bool HasEmptyHands()
    {
        var inv = Inventory.main;
        return inv == null || inv.GetHeldObject() == null;
    }

    private static bool TryGetHarvestSource(MonoBehaviour target, out MonoBehaviour source, out HarvestAction action)
    {
        source = null!;
        action = HarvestAction.Generic;

        if (target is PickPrefab pick)
        {
            var parentPlant = pick.GetComponentInParent<GrownPlant>();
            if (parentPlant != null && HasPickableChildren(parentPlant, out action))
            {
                source = parentPlant;
                return true;
            }
        }

        if (HasPickableChildren(target, out action)
            || HasSeedHarvestOutput(target, out action)
            || HasSeedPickupOutput(target, out action)
            || HasKnifeHarvestOutput(target, out action))
        {
            source = target;
            return true;
        }

        return false;
    }

    private static bool HasPickableChildren(MonoBehaviour target, out HarvestAction action)
    {
        action = HarvestAction.Generic;
        var grownPlant = target as GrownPlant;
        if (grownPlant == null)
            return false;

        var foundAny = false;
        var hasSeeds = false;
        var hasGeneric = false;
        var picks = grownPlant.GetComponentsInChildren<PickPrefab>();
        foreach (var pick in picks)
        {
            if (!TryGetPickAction(pick, out var pickAction))
                continue;

            foundAny = true;
            hasSeeds |= pickAction == HarvestAction.Seeds;
            hasGeneric |= pickAction == HarvestAction.Generic;
        }

        if (!foundAny)
            return false;

        action = hasSeeds && !hasGeneric ? HarvestAction.Seeds : HarvestAction.Generic;
        return true;
    }

    private static bool TryGetPickAction(PickPrefab pick, out HarvestAction action)
    {
        action = HarvestAction.Generic;
        if (pick == null)
            return false;

        if (TryGetPickHarvestOutput(pick, out var harvestOutput) && IsSeedOrSporeOutput(harvestOutput))
        {
            action = HarvestAction.Seeds;
            return true;
        }

        if (pick.pickTech <= TechType.None)
            return false;

        if (IsCultivatedSelfPickup(pick, pick.pickTech))
            return false;

        action = IsSeedOrSporeOutput(pick.pickTech) ? HarvestAction.Seeds : HarvestAction.Generic;
        return true;
    }

    private static bool TryGetPickHarvestOutput(PickPrefab pick, out TechType harvestOutput)
    {
        harvestOutput = TechType.None;
        if (pick == null)
            return false;

        if (pick.pickTech > TechType.None)
        {
            harvestOutput = TechData.GetHarvestOutput(pick.pickTech);
            if (harvestOutput > TechType.None)
                return true;
        }

        return TryGetHarvestOutput(pick, out harvestOutput);
    }

    private static bool HasSeedHarvestOutput(MonoBehaviour target, out HarvestAction action)
    {
        action = HarvestAction.Generic;
        if (!TryGetHarvestOutput(target, out var harvestOutput))
            return false;

        if (!IsSeedOrSporeOutput(harvestOutput))
            return false;

        action = HarvestAction.Seeds;
        return true;
    }

    private static bool HasSeedPickupOutput(MonoBehaviour target, out HarvestAction action)
    {
        action = HarvestAction.Generic;
        var grownPlant = target as GrownPlant;
        var seedPickup = grownPlant?.seed?.pickupable;
        if (seedPickup == null)
            return false;

        if (!IsSeedOrSporeOutput(seedPickup.GetTechType()))
            return false;

        action = HarvestAction.Seeds;
        return true;
    }

    private static bool HasKnifeHarvestOutput(MonoBehaviour target, out HarvestAction action)
    {
        action = HarvestAction.Generic;
        if (!IsKnifeHarvestTarget(target) || !TryGetHarvestOutput(target, out var harvestOutput))
            return false;

        if (IsCultivatedSelfPickup(target, harvestOutput))
            return false;

        action = IsSeedOrSporeOutput(harvestOutput) ? HarvestAction.Seeds : HarvestAction.Plant;
        return true;
    }

    private static bool IsCultivatedSelfPickup(Component target, TechType output)
    {
        if (output <= TechType.None || IsSeedOrSporeOutput(output))
            return false;

        var grownPlant = target.GetComponentInParent<GrownPlant>();
        var seedPickup = grownPlant?.seed?.pickupable;
        return seedPickup != null && seedPickup.GetTechType() == output;
    }

    private static bool IsKnifeHarvestTarget(MonoBehaviour target)
    {
        var liveMixin = target.GetComponent<LiveMixin>();
        if (liveMixin == null || liveMixin.health <= 0f || !Knife.IsValidTarget(liveMixin))
            return false;

        var techType = CraftData.GetTechType(target.gameObject);
        var harvestType = TechData.GetHarvestType(techType);
        if (harvestType is not (HarvestType.DamageAlive or HarvestType.DamageDead))
            return false;

        return true;
    }

    private static bool TryGetHarvestOutput(MonoBehaviour target, out TechType harvestOutput)
    {
        harvestOutput = TechType.None;
        var liveMixin = target.GetComponent<LiveMixin>();
        if (liveMixin == null || liveMixin.health <= 0f)
            return false;

        var techType = CraftData.GetTechType(target.gameObject);
        harvestOutput = TechData.GetHarvestOutput(techType);
        if (harvestOutput <= TechType.None)
            return false;

        return true;
    }

    private static void AppendHarvestHint(HarvestAction action)
    {
        var current = HandReticle.main.textHand ?? string.Empty;
        var text = Language.main.Get(GetHarvestTextKey(action));
        if (current.Contains(text))
            return;

        var binding = FormatHarvestBinding();
        if (string.IsNullOrEmpty(binding))
            return;

        var hint = Language.main.GetFormat("HandReticleAddButtonFormat", text, binding);
        HandReticle.main.SetTextRaw(
            HandReticle.TextType.Hand,
            string.IsNullOrEmpty(current) ? hint : current + "\n" + hint);
    }

    private static string GetHarvestTextKey(HarvestAction action)
    {
        return action switch
        {
            HarvestAction.Seeds => HarvestSeedsTextKey,
            HarvestAction.Plant => HarvestPlantTextKey,
            _ => HarvestTextKey,
        };
    }

    private static bool IsHarvestHotkeyDown()
    {
        if (!EasySeedsInput.GetButtonDown())
            return false;

        return IsConfiguredModifierHeld();
    }

    private static bool IsConfiguredModifierHeld()
    {
        return Config.EasySeedsHarvestModifier switch
        {
            "None" => true,
            "Ctrl" => Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl),
            "Alt" => Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt),
            "LeftShift" => Input.GetKey(KeyCode.LeftShift),
            "RightShift" => Input.GetKey(KeyCode.RightShift),
            "LeftCtrl" => Input.GetKey(KeyCode.LeftControl),
            "RightCtrl" => Input.GetKey(KeyCode.RightControl),
            "LeftAlt" => Input.GetKey(KeyCode.LeftAlt),
            "RightAlt" => Input.GetKey(KeyCode.RightAlt),
            _ => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
        };
    }

    private static string FormatHarvestBinding()
    {
        var button = EasySeedsInput.FormatBinding();
        var modifier = Config.EasySeedsHarvestModifier;
        if (string.IsNullOrEmpty(modifier) || modifier == "None")
            return button;

        return $"{GetModifierDisplayName(modifier)} + {button}";
    }

    private static string GetModifierDisplayName(string modifier)
    {
        return modifier switch
        {
            "LeftShift" => InferiusQoL.Localization.L.Get("InferiusQoL.Input.LeftShift"),
            "RightShift" => InferiusQoL.Localization.L.Get("InferiusQoL.Input.RightShift"),
            "LeftCtrl" => InferiusQoL.Localization.L.Get("InferiusQoL.Input.LeftCtrl"),
            "RightCtrl" => InferiusQoL.Localization.L.Get("InferiusQoL.Input.RightCtrl"),
            "LeftAlt" => InferiusQoL.Localization.L.Get("InferiusQoL.Input.LeftAlt"),
            "RightAlt" => InferiusQoL.Localization.L.Get("InferiusQoL.Input.RightAlt"),
            _ => modifier,
        };
    }

    private static void ConsumeMatchingHandInput(GUIHand hand)
    {
        if (hand == null || !InputCompatibility.IsInitialized)
            return;

        ConsumeIfHarvestSharesBinding(hand, GameInput.Button.LeftHand);
        ConsumeIfHarvestSharesBinding(hand, GameInput.Button.RightHand);
        ConsumeIfHarvestSharesBinding(hand, GameInput.Button.AltTool);
    }

    private static void ConsumeIfHarvestSharesBinding(GUIHand hand, GameInput.Button button)
    {
        if (!SharesKeyboardBinding(EasySeedsInput.HarvestSeeds, button))
            return;

        hand.UseInput(
            button,
            GUIHand.InputState.Down | GUIHand.InputState.Held | GUIHand.InputState.Up);
    }

    private static bool SharesKeyboardBinding(GameInput.Button a, GameInput.Button b)
    {
        return BindingsMatch(a, b, GameInput.BindingSet.Primary, GameInput.BindingSet.Primary)
            || BindingsMatch(a, b, GameInput.BindingSet.Primary, GameInput.BindingSet.Secondary)
            || BindingsMatch(a, b, GameInput.BindingSet.Secondary, GameInput.BindingSet.Primary)
            || BindingsMatch(a, b, GameInput.BindingSet.Secondary, GameInput.BindingSet.Secondary);
    }

    private static bool BindingsMatch(GameInput.Button a, GameInput.Button b, GameInput.BindingSet aSet, GameInput.BindingSet bSet)
    {
        var aBinding = GameInput.GetBinding(GameInput.Device.Keyboard, a, aSet);
        var bBinding = GameInput.GetBinding(GameInput.Device.Keyboard, b, bSet);

        return !string.IsNullOrWhiteSpace(aBinding)
            && string.Equals(aBinding, bBinding, StringComparison.OrdinalIgnoreCase);
    }

    private static void Harvest(MonoBehaviour source)
    {
        if (HarvestPickableChildren(source))
            return;

        if (GiveSeedHarvestOutput(source))
            return;

        if (GiveSeedPickupOutput(source))
            return;

        GiveFromHarvestOutput(source);
    }

    private static bool HarvestPickableChildren(MonoBehaviour source)
    {
        var grownPlant = source as GrownPlant;
        if (grownPlant == null)
            return false;

        var pickedAny = false;
        var picks = grownPlant.GetComponentsInChildren<PickPrefab>();
        foreach (var pick in picks)
        {
            if (!TryGetPickAction(pick, out _))
                continue;

            if (TryGetPickHarvestOutput(pick, out var harvestOutput) && IsSeedOrSporeOutput(harvestOutput))
                GiveFromPickHarvestOutput(pick, harvestOutput);
            else
                source.StartCoroutine(AddPickToInventory(pick));

            pickedAny = true;
        }

        return pickedAny;
    }

    private static IEnumerator AddPickToInventory(PickPrefab pick)
    {
        var result = new TaskResult<GameObject>();
        yield return CraftData.AddToInventoryAsync(pick.pickTech, result, 1, noMessage: false, spawnIfCantAdd: false);
        if (result.Get() != null)
            pick.SetPickedUp();
    }

    private static void GiveFromPickHarvestOutput(PickPrefab pick, TechType harvestOutput)
    {
        var harvestSource = pick.pickTech > TechType.None
            ? pick.pickTech
            : CraftData.GetTechType(pick.gameObject);

        var liveMixin = pick.GetComponent<LiveMixin>();
        if (liveMixin == null || liveMixin.health <= 0f)
        {
            QoLLog.Debug(Category.EasySeeds, $"No living LiveMixin for {harvestSource}");
            return;
        }

        var itemSize = TechData.GetItemSize(harvestOutput);
        if (Player.main != null && !Player.main.HasInventoryRoom(itemSize.x, itemSize.y))
        {
            ErrorMessage.AddWarning(Language.main.Get("InventoryFull"));
            return;
        }

        var amount = Mathf.CeilToInt(liveMixin.health / HealthPerHarvestItem) + TechData.GetHarvestFinalCutBonus(harvestSource);
        if (amount <= 0)
            return;

        liveMixin.TakeDamage(Mathf.CeilToInt(liveMixin.health), pick.transform.position);
        CraftData.AddToInventory(harvestOutput, amount, noMessage: false, spawnIfCantAdd: false);
    }

    private static bool GiveSeedHarvestOutput(MonoBehaviour plant)
    {
        if (!TryGetHarvestOutput(plant, out var harvestOutput) || !IsSeedOrSporeOutput(harvestOutput))
            return false;

        GiveFromHarvestOutput(plant);
        return true;
    }

    private static bool GiveSeedPickupOutput(MonoBehaviour plant)
    {
        var grownPlant = plant as GrownPlant;
        var seedPickup = grownPlant?.seed?.pickupable;
        if (seedPickup == null)
            return false;

        var seedTechType = seedPickup.GetTechType();
        if (!IsSeedOrSporeOutput(seedTechType))
            return false;

        var liveMixin = plant.GetComponent<LiveMixin>();
        if (liveMixin == null || liveMixin.health <= 0f)
        {
            QoLLog.Debug(Category.EasySeeds, $"No living LiveMixin for seed pickup {seedTechType}");
            return true;
        }

        var itemSize = TechData.GetItemSize(seedTechType);
        if (Player.main != null && !Player.main.HasInventoryRoom(itemSize.x, itemSize.y))
        {
            ErrorMessage.AddWarning(Language.main.Get("InventoryFull"));
            return true;
        }

        var amount = Mathf.CeilToInt(liveMixin.health / HealthPerHarvestItem);
        if (amount <= 0)
            return true;

        liveMixin.TakeDamage(Mathf.CeilToInt(liveMixin.health), plant.transform.position);
        CraftData.AddToInventory(seedTechType, amount, noMessage: false, spawnIfCantAdd: false);
        return true;
    }

    private static void GiveFromHarvestOutput(MonoBehaviour plant)
    {
        var techType = CraftData.GetTechType(plant.gameObject);
        var harvestOutput = TechData.GetHarvestOutput(techType);
        if (harvestOutput <= TechType.None)
        {
            QoLLog.Debug(Category.EasySeeds, $"No harvest output for {techType}");
            return;
        }

        var liveMixin = plant.GetComponent<LiveMixin>();
        if (liveMixin == null || liveMixin.health <= 0f)
        {
            QoLLog.Debug(Category.EasySeeds, $"No living LiveMixin for {techType}");
            return;
        }

        var itemSize = TechData.GetItemSize(harvestOutput);
        if (Player.main != null && !Player.main.HasInventoryRoom(itemSize.x, itemSize.y))
        {
            ErrorMessage.AddWarning(Language.main.Get("InventoryFull"));
            return;
        }

        var amount = Mathf.CeilToInt(liveMixin.health / HealthPerHarvestItem) + TechData.GetHarvestFinalCutBonus(techType);
        if (amount <= 0)
            return;

        liveMixin.TakeDamage(Mathf.CeilToInt(liveMixin.health), plant.transform.position);
        CraftData.AddToInventory(harvestOutput, amount, noMessage: false, spawnIfCantAdd: false);
    }

    private static bool IsSeedOrSporeOutput(TechType techType)
    {
        var name = techType.AsString();
        return name.IndexOf("Seed", StringComparison.Ordinal) >= 0
            || name.EndsWith("Spore", StringComparison.Ordinal);
    }

    [HarmonyPatch(typeof(GrownPlant), nameof(GrownPlant.OnHandHover))]
    private static class GrownPlantOnHandHoverPatch
    {
        public static void Postfix(GrownPlant __instance, GUIHand hand)
        {
            OnPlantHover(__instance, hand);
        }
    }

    [HarmonyPatch(typeof(PickPrefab), nameof(PickPrefab.OnHandHover))]
    private static class PickPrefabOnHandHoverPatch
    {
        public static void Postfix(PickPrefab __instance, GUIHand hand)
        {
            OnPlantHover(__instance, hand);
        }
    }
}
