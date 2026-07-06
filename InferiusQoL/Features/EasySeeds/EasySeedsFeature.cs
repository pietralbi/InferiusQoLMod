namespace InferiusQoL.Features.EasySeeds;

using System;
using System.Collections;
using System.Linq;
using HarmonyLib;
using InferiusQoL.Config;
using InferiusQoL.Logging;
using UnityEngine;
using UWE;

internal static class EasySeedsFeature
{
    private const float HealthPerSeed = 25f;
    private const string HarvestTextKey = "InferiusQoL.EasySeeds.HarvestSeeds";

    private static InferiusConfig Config => InferiusConfig.Instance;
    private static bool Enabled => Config.EasySeedsEnabled && EasySeedsInput.HarvestSeeds != GameInput.Button.None;

    internal static void OnPlantHover(MonoBehaviour target, GUIHand hand)
    {
        if (!Enabled || target == null || HandReticle.main == null)
            return;

        if (!TryGetSeedSource(target, out var source))
            return;

        AppendHarvestHint();

        if (!IsHarvestHotkeyDown())
            return;

        ConsumeMatchingHandInput(hand);
        Harvest(source);
        GameInput.ClearInput();
    }

    private static bool TryGetSeedSource(MonoBehaviour target, out MonoBehaviour source)
    {
        source = null!;

        if (target is GrownPlant grownPlant)
        {
            if (grownPlant.seed?.pickupable == null)
                return false;

            source = grownPlant;
            return true;
        }

        if (target is PickPrefab && target.GetComponent<LiveMixin>() != null)
        {
            source = target;
            return true;
        }

        return false;
    }

    private static void AppendHarvestHint()
    {
        var current = HandReticle.main.textHand ?? string.Empty;
        var text = Language.main.Get(HarvestTextKey);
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

    private static bool IsHarvestHotkeyDown()
    {
        if (!GameInput.GetButtonDown(EasySeedsInput.HarvestSeeds))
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
        var button = GameInput.FormatButton(EasySeedsInput.HarvestSeeds, false);
        var modifier = Config.EasySeedsHarvestModifier;
        if (string.IsNullOrEmpty(modifier) || modifier == "None")
            return button;

        return $"{GetModifierDisplayName(modifier)} + {button}";
    }

    private static string GetModifierDisplayName(string modifier)
    {
        return modifier switch
        {
            "LeftShift" => "Left Shift",
            "RightShift" => "Right Shift",
            "LeftCtrl" => "Left Ctrl",
            "RightCtrl" => "Right Ctrl",
            "LeftAlt" => "Left Alt",
            "RightAlt" => "Right Alt",
            _ => modifier,
        };
    }

    private static void ConsumeMatchingHandInput(GUIHand hand)
    {
        if (hand == null || !GameInput.IsInitialized)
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
        var pickPrefabs = source is GrownPlant grownPlant
            ? grownPlant.GetComponentsInChildren<PickPrefab>().Where(pickPrefab => pickPrefab.gameObject.activeInHierarchy).ToArray()
            : System.Array.Empty<PickPrefab>();

        if (pickPrefabs.Length > 0)
        {
            foreach (var pickPrefab in pickPrefabs)
            {
                if (pickPrefab != null && pickPrefab.AllowedToPickUp() && !pickPrefab.isAddingToInventory)
                {
                    pickPrefab.isAddingToInventory = true;
                    source.StartCoroutine(AddToInventoryCoroutine(pickPrefab));
                }
            }

            return;
        }

        GiveSeedsFromHarvestOutput(source);
    }

    private static IEnumerator AddToInventoryCoroutine(PickPrefab pickPrefab)
    {
        var result = new TaskResult<GameObject>();
        yield return CraftData.AddToInventoryAsync(pickPrefab.pickTech, result, 1, noMessage: false, spawnIfCantAdd: false);

        if (result.Get() != null)
            pickPrefab.SetPickedUp();

        pickPrefab.isAddingToInventory = false;
    }

    private static void GiveSeedsFromHarvestOutput(MonoBehaviour plant)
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

        var amount = Mathf.CeilToInt(liveMixin.health / HealthPerSeed) + TechData.GetHarvestFinalCutBonus(techType);
        if (amount <= 0)
            return;

        liveMixin.TakeDamage(Mathf.CeilToInt(liveMixin.health), plant.transform.position);
        CraftData.AddToInventory(harvestOutput, amount, noMessage: false, spawnIfCantAdd: false);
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
