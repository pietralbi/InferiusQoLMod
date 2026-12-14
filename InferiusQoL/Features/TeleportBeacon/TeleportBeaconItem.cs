namespace InferiusQoL.Features.TeleportBeacon;

using System.Collections.Generic;
using InferiusQoL.Logging;
using Nautilus.Assets;
using Nautilus.Assets.Gadgets;
using Nautilus.Assets.PrefabTemplates;
using Nautilus.Crafting;
using Nautilus.Handlers;
using UnityEngine;

/// <summary>
/// Teleport Beacon: buildable interior piece cloned from vanilla PowerTransmitter.
/// It keeps the transmitter/beacon silhouette but replaces the vanilla power-link
/// behavior with the teleport menu.
/// </summary>
public static class TeleportBeaconItem
{
    public const string ClassId = "InferiusTeleportBeacon";
    private const string BaseTexture = "Teleport_Base.png";
    private const string IllumTexture = "Teleport_Illum.png";
    private const string NormalTexture = "Teleport_Norm.png";

    public static TechType TechType { get; private set; } = TechType.None;

    public static void Register()
    {
        var info = PrefabInfo.WithTechType(
            ClassId,
            "Teleport Beacon",
            "Transfers personnel between linked habitat beacons. Requires power at both endpoints.");

        info.WithIcon(InferiusQoL.Assets.IconLoader.LoadOrFallback("Teleport.png", TechType.Beacon));

        var prefab = new CustomPrefab(info);

        var cloneTemplate = new CloneTemplate(info, TechType.PowerTransmitter)
        {
            ModifyPrefab = (obj) =>
            {
                var powerTransmitter = obj.GetComponent("PowerTransmitter") as Component;
                if (powerTransmitter != null)
                    Object.DestroyImmediate(powerTransmitter);

                if (obj.GetComponent<TeleportBeaconBehavior>() == null)
                    obj.AddComponent<TeleportBeaconBehavior>();

                ApplySkin(obj);

                // Override TechTag + Constructable techType to our custom type; the clone inherited vanilla.
                var techTag = obj.GetComponent<TechTag>();
                if (techTag != null)
                    techTag.type = info.TechType;

                var constructable = obj.GetComponent<Constructable>();
                if (constructable != null)
                {
                    constructable.techType = info.TechType;
                    constructable.allowedOnGround = true;
                    constructable.allowedInBase = true;
                    constructable.allowedInSub = true;
                    constructable.allowedOutside = false;
                    constructable.allowedOnConstructables = true;
                    constructable.allowedOnWall = false;
                    constructable.allowedOnCeiling = false;
                    constructable.rotationEnabled = true;
                    constructable.deconstructionAllowed = true;
                    constructable.forceUpright = true;
                }

                QoLLog.Info(Category.Teleport,
                    $"ModifyPrefab TeleportBeacon: Constructable {(constructable != null ? "set" : "MISSING")}, TechTag {(techTag != null ? "set" : "MISSING")}");
            },
        };
        prefab.SetGameObject(cloneTemplate);

        prefab.SetPdaGroupCategory(TechGroup.InteriorPieces, TechCategory.InteriorPiece);
        prefab.SetUnlock(TechType.NuclearReactorBlueprint);

        // Habitat Builder buildable: DO NOT USE WithFabricatorType.
        // CraftTree.Type.Constructor = Mobile Vehicle Bay, which was an earlier
        // mistake. Interior pieces are added to the Habitat Builder automatically
        // through TechGroup.InteriorPieces.
        prefab.SetRecipe(new RecipeData
        {
            craftAmount = 1,
            Ingredients = new List<Ingredient>
            {
                new Ingredient(TechType.Titanium, 2),
                new Ingredient(TechType.AdvancedWiringKit, 1),
                new Ingredient(TechType.Kyanite, 1),
                new Ingredient(TechType.Polyaniline, 1),
                new Ingredient(TechType.PrecursorIonCrystal, 1),
                new Ingredient(TechType.UraniniteCrystal, 2),
            }
        });

        prefab.Register();
        TechType = info.TechType;

        InferiusQoL.CreativeModeUnlocks.UnlockOnStart(
            Category.Teleport,
            "Teleport Beacon",
            TechType);

        QoLLog.Info(Category.Teleport, $"Registered Teleport Beacon as {TechType} (unlocks after Nuclear Reactor blueprint)");
    }

    private static void ApplySkin(GameObject obj)
    {
        var baseTex = InferiusQoL.Assets.IconLoader.LoadTextureFromAssets(BaseTexture);
        var illumTex = InferiusQoL.Assets.IconLoader.LoadTextureFromAssets(IllumTexture);
        var normalTex = InferiusQoL.Assets.IconLoader.LoadTextureFromAssets(NormalTexture);

        // PowerTransmitter reuses/mirrors UV islands across several visible parts.
        // Detailed custom emissive or runtime-loaded normal maps can make that
        // reuse obvious, but keep the maps enabled while the texture set is
        // being iterated and verified in-game.
        var renderers = obj.GetComponentsInChildren<Renderer>(true);
        int materialCount = 0;
        foreach (var renderer in renderers)
        {
            if (renderer == null) continue;

            foreach (var material in renderer.materials)
            {
                if (material == null) continue;
                materialCount++;

                SetTextureIfPresent(material, "_MainTex", baseTex);
                SetTextureIfPresent(material, "_Illum", illumTex);
                SetTextureIfPresent(material, "_EmissionMap", illumTex);
                SetTextureIfPresent(material, "_EmissionLM", illumTex);
                SetTextureIfPresent(material, "_BumpMap", normalTex);
                SetTextureIfPresent(material, "_NormalAndRoughnessTexture", normalTex);
                SetTextureIfPresent(material, "_NormalsTex", normalTex);

                if (illumTex != null)
                {
                    material.EnableKeyword("_EMISSION");
                    material.EnableKeyword("MARMO_EMISSION");
                    SetColorIfPresent(material, "_EmissionColor", Color.white);
                    SetFloatIfPresent(material, "_EmissionScale", 1f);
                    SetFloatIfPresent(material, "_GlowStrength", 1f);
                }

                if (normalTex != null)
                {
                    material.EnableKeyword("_NORMALMAP");
                    material.EnableKeyword("MARMO_NORMALMAP");
                    SetFloatIfPresent(material, "_BumpScale", 1f);
                }
            }
        }

        QoLLog.Info(Category.Teleport,
            $"Applied Teleport Beacon skin to {renderers.Length} renderers / {materialCount} materials");
    }

    private static void SetTextureIfPresent(Material material, string property, Texture2D? texture)
    {
        if (texture == null || !material.HasProperty(property)) return;
        material.SetTexture(property, texture);
    }

    private static void SetColorIfPresent(Material material, string property, Color color)
    {
        if (!material.HasProperty(property)) return;
        material.SetColor(property, color);
    }

    private static void SetFloatIfPresent(Material material, string property, float value)
    {
        if (!material.HasProperty(property)) return;
        material.SetFloat(property, value);
    }

}
