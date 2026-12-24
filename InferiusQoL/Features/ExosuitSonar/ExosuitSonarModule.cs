namespace InferiusQoL.Features.ExosuitSonar;

using HarmonyLib;
using InferiusQoL.Features.Audio;
using InferiusQoL.Localization;
using InferiusQoL.Logging;
#if BELOWZERO
using System.Collections.Generic;
using Nautilus.Crafting;
#endif
using Nautilus.Handlers;
using UnityEngine;

public static class ExosuitSonarModule
{
    public const string ClassId = "InferiusExosuitSonarModule";

    private const float VanillaSonarCooldownSeconds = 5f;
#if BELOWZERO
    private const float SonarEnergyCost = 1f;
    private static EquipmentType _sharedModuleType;
#endif

    public static TechType TechType { get; private set; } = TechType.None;

    public static void Register()
    {
        // Both games ship the Seamoth sonar prefab. BZ marks the item obsolete
        // and omits its recipe, so restore its data using the native item ID.
#pragma warning disable CS0612
        TechType = TechType.SeamothSonarModule;
#pragma warning restore CS0612
#if BELOWZERO
        _sharedModuleType = EnumHandler.AddEntry<EquipmentType>(ClassId).Value;
        CraftDataHandler.SetEquipmentType(TechType, _sharedModuleType);
        CraftDataHandler.SetQuickSlotType(TechType, QuickSlotType.Instant);
        CraftDataHandler.SetItemSize(TechType, 1, 1);
        CraftDataHandler.AddToGroup(TechGroup.VehicleUpgrades, TechCategory.VehicleUpgrades, TechType);

        CommonVehicleModuleCrafting.AddNativeRecipe(TechType, new RecipeData
        {
            craftAmount = 1,
            Ingredients = new List<Ingredient>
            {
                new Ingredient(TechType.CopperWire, 1),
                new Ingredient(TechType.Magnetite, 1),
                new Ingredient(TechType.AluminumOxide, 1),
            },
        });

        // Check the Scanner Room blueprint when restoring known tech from an
        // existing save as well as when the player first learns it.
        KnownTechHandler.SetCompoundUnlock(TechType, new List<TechType> { TechType.BaseMapRoom });
        InferiusQoL.CreativeModeUnlocks.UnlockOnStart(Category.Exosuit, "Sonar Module", TechType);
        CraftDataHandler.SetEnergyCost(TechType, SonarEnergyCost);
#else
        CraftDataHandler.SetEquipmentType(TechType, EquipmentType.VehicleModule);
        CraftTreeHandler.RemoveNode(CraftTree.Type.SeamothUpgrades, "SeamothModules", "SeamothSonarModule");
        CraftTreeHandler.AddCraftingNode(CraftTree.Type.SeamothUpgrades, TechType, "CommonModules");
#endif
        L.ApplyAlias(ClassId, "SeamothSonarModule");
        L.ApplyAlias("Tooltip_" + ClassId, "Tooltip_SeamothSonarModule");
        QoLLog.Info(Category.Exosuit, $"Registered Sonar Module as {TechType}");
    }

    private static bool IsSonar(TechType techType)
    {
        return TechType != TechType.None && techType == TechType;
    }

    private static void Ping(Component vehicle, float[] timeUsed, float[] cooldown, int slotID)
    {
        timeUsed[slotID] = Time.time;
        cooldown[slotID] = VanillaSonarCooldownSeconds;
        var root = SNCameraRoot.main;
        if (root != null && root.mainCam != null)
            PingCamera(root.mainCam);

        VanillaSonarAudio.Play(
            VanillaSonarAudio.GetSeamothSonarAsset(),
            vehicle.transform.position);
    }

    private static void PingCamera(Camera camera)
    {
        var effect = camera.GetComponent<SonarScreenFX>();
#if BELOWZERO
        if (effect == null || effect._shader == null)
        {
            var shader = Shader.Find("Image Effects/Sonar");
            if (shader == null || !shader.isSupported)
            {
                QoLLog.Warning(Category.Exosuit, "Sonar shader is unavailable.");
                return;
            }

            if (effect == null)
                effect = camera.gameObject.AddComponent<SonarScreenFX>();
            effect._shader = shader;
        }
        camera.depthTextureMode |= DepthTextureMode.Depth;
#endif
        if (effect != null)
            effect.Ping();
    }

    [HarmonyPatch(typeof(Vehicle), nameof(Vehicle.OnUpgradeModuleUse))]
    private static class VehicleOnUpgradeModuleUsePatch
    {
        public static bool Prefix(Vehicle __instance, TechType techType, int slotID)
        {
            if (!IsSonar(techType) || __instance is not Exosuit)
                return true;

            Ping(__instance, __instance.quickSlotTimeUsed, __instance.quickSlotCooldown, slotID);
            return false;
        }
    }

#if BELOWZERO
    [HarmonyPatch(typeof(KnownTech), nameof(KnownTech.Deserialize))]
    private static class RestoreSonarBlueprintPatch
    {
        private static void Postfix()
        {
            if (TechType == TechType.None)
                return;

            // An existing save can already have analyzed the Scanner Room.
            // Reconcile after all saved blueprints have been restored.
            var hasScannerRoom = KnownTech.Contains(TechType.BaseMapRoom);
            if (hasScannerRoom && !KnownTech.Contains(TechType))
                KnownTech.Add(TechType, unlockEncyclopedia: false, verbose: false);

            Plugin.Logger.LogInfo($"[Sonar] ScannerRoom={hasScannerRoom}, unlocked={KnownTech.Contains(TechType)}, " +
                $"ingredients={TechData.GetIngredients(TechType)?.Count ?? 0}");
        }
    }

    [HarmonyPatch(typeof(uGUI_CraftingMenu), nameof(uGUI_CraftingMenu.Open))]
    private static class SonarMenuDiagnostics
    {
        private static void Postfix(uGUI_CraftingMenu __instance, CraftTree.Type treeType)
        {
            if (TechType == TechType.None || (treeType != CraftTree.Type.Fabricator &&
                treeType != CraftTree.Type.SeamothUpgrades))
                return;

            // Read the menu's filtered tree after the game has built the UI.
            TreeNode? parent = __instance.tree;
            if (treeType == CraftTree.Type.Fabricator)
                parent = parent?["Upgrades"];

            var tab = parent?[CommonVehicleModuleCrafting.CommonModulesTab];
            var id = TechType.AsString();
            var sprite = SpriteManager.Get(TechType);
            Plugin.Logger.LogInfo($"[Sonar] menu={treeType}, tab={tab != null}, " +
                $"visible={tab?[id] != null}, name={Language.main.Get(id)}, icon={sprite?.name}");
        }
    }

    [HarmonyPatch(typeof(Equipment), nameof(Equipment.IsCompatible))]
    private static class SonarEquipmentCompatibilityPatch
    {
        private static void Postfix(EquipmentType itemType, EquipmentType slotType, ref bool __result)
        {
            if (_sharedModuleType != EquipmentType.None && itemType == _sharedModuleType)
                __result = slotType == EquipmentType.ExosuitModule || slotType == EquipmentType.SeaTruckModule;
        }
    }

    [HarmonyPatch(typeof(SeaTruckUpgrades), "OnUpgradeModuleUse")]
    private static class SeatruckOnUpgradeModuleUsePatch
    {
        private static bool Prefix(SeaTruckUpgrades __instance, TechType techType, int slotID)
        {
            if (!IsSonar(techType))
                return true;

            Ping(__instance, __instance.quickSlotTimeUsed, __instance.quickSlotCooldown, slotID);
            return false;
        }
    }
#endif
    // Load the original mod prefab ID as the vanilla sonar. The instantiated
    // prefab supplies the vanilla class ID when the item is saved again.
    [HarmonyPatch(typeof(ProtobufSerializer), "InstantiatePrefabAsync")]
    private static class LegacySonarMigrationPatch
    {
        private static void Prefix(ProtobufSerializer.GameObjectData gameObjectData)
        {
            if (gameObjectData.ClassId != ClassId)
                return;

#pragma warning disable CS0612
            var nativeId = CraftData.GetClassIdForTechType(TechType.SeamothSonarModule);
#pragma warning restore CS0612
            if (!string.IsNullOrEmpty(nativeId))
                gameObjectData.ClassId = nativeId;
        }
    }
}
