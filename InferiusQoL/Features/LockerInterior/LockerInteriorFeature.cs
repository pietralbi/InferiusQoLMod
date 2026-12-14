namespace InferiusQoL.Features.LockerInterior;

using System;
using System.Collections.Generic;
using HarmonyLib;
using InferiusQoL.Config;
#if SUBNAUTICA
using InferiusQoL.Features.InventoryStacking;
#endif
using InferiusQoL.Logging;
using UnityEngine;
using Object = UnityEngine.Object;

public static class LockerInteriorFeature
{
    private const string InteriorName = "InferiusQoL_LockerInterior";

    private static readonly HashSet<LockerInteriorController> Controllers = new();

    internal static bool IsEnabled => InferiusConfig.Instance.LockerInteriorEnabled && !InferiusQoL.Plugin.HasVisibleLockerInterior;

    internal static void Register(LockerInteriorController controller)
    {
        if (controller != null)
            Controllers.Add(controller);
    }

    internal static void Unregister(LockerInteriorController controller)
    {
        if (controller != null)
            Controllers.Remove(controller);
    }

    internal static void AttachOrRefresh(StorageContainer sc)
    {
        if (sc == null || !IsFullLocker(sc))
            return;

        if (!IsEnabled)
        {
            DestroyInterior(sc);
            return;
        }

        var controller = sc.GetComponent<LockerInteriorController>();
        if (controller == null)
            controller = sc.gameObject.AddComponent<LockerInteriorController>();

        controller.Initialize(sc);
        controller.RequestRefresh();
    }

    public static void ApplyRuntime()
    {
        foreach (var controller in Object.FindObjectsOfType<LockerInteriorController>())
        {
            if (controller == null)
                continue;

            if (!IsEnabled)
            {
                controller.ClearInterior();
                Object.Destroy(controller);
            }
            else
            {
                controller.RequestRefresh();
            }
        }

        if (!IsEnabled)
            return;

        foreach (var sc in Object.FindObjectsOfType<StorageContainer>())
            AttachOrRefresh(sc);
    }

    internal static void NotifyPickupChanged(Pickupable pickupable)
    {
        if (!IsEnabled || pickupable == null)
            return;

        foreach (var controller in Controllers)
        {
            if (controller != null && controller.ContainsPickup(pickupable))
                controller.RequestRefresh();
        }
    }

    internal static bool IsFullLocker(StorageContainer sc)
    {
        if (sc == null)
            return false;

        var prefabRoot = sc.prefabRoot;
        if (prefabRoot != null && prefabRoot.name == "Locker(Clone)")
            return true;

        var techTag = sc.GetComponent<TechTag>() ?? sc.GetComponentInParent<TechTag>();
        if (techTag != null && techTag.type == TechType.Locker)
            return true;

        var constructable = sc.GetComponent<Constructable>() ?? sc.GetComponentInParent<Constructable>();
        return constructable != null && constructable.techType == TechType.Locker;
    }

    internal static GameObject GetOrCreateInterior(StorageContainer sc)
    {
        var root = sc.prefabRoot != null ? sc.prefabRoot : sc.gameObject;
        var existing = root.transform.Find(InteriorName);
        if (existing != null)
            return existing.gameObject;

        var interior = new GameObject(InteriorName);
        interior.transform.SetParent(root.transform, false);
        interior.transform.localPosition = Vector3.zero;
        interior.transform.localRotation = Quaternion.identity;
        interior.transform.localScale = Vector3.one;
        return interior;
    }

    internal static void DestroyInterior(StorageContainer sc)
    {
        var root = sc != null && sc.prefabRoot != null ? sc.prefabRoot : sc?.gameObject;
        if (root == null)
            return;

        var interior = root.transform.Find(InteriorName);
        if (interior != null)
            Object.Destroy(interior.gameObject);
    }
}

public sealed class LockerInteriorController : MonoBehaviour
{
    private const float ShelfWidth = 1.072f;
    private const float ShelfTopY = 1.58803f;
    private const float ShelfBottomY = 0.046258f;
    private const float ShelfZ = -0.12f;
    private const float MaxItemHeight = 0.24f;
    private const float MaxItemDepth = 0.38f;
    private const float CellWidthFill = 1.55f;
    private const float MinItemScale = 0.001f;
    private const float MaxItemScale = 2.25f;
    private const int BaselineItemsPerShelf = 8;
    private const int MaxShelves = 6;

    private readonly List<StoredItemView> _items = new();
    private StorageContainer? _storage;
    private GameObject? _interior;
    private bool _subscribed;
    private bool _dirty;

    internal Transform? StorageRoot => _storage != null && _storage.storageRoot != null ? _storage.storageRoot.transform : null;

    internal void Initialize(StorageContainer storage)
    {
        if (_storage == storage)
            return;

        Unsubscribe();
        _storage = storage;
        Subscribe();
    }

    private void OnEnable()
    {
        LockerInteriorFeature.Register(this);
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
        LockerInteriorFeature.Unregister(this);
    }

    private void OnDestroy()
    {
        Unsubscribe();
        LockerInteriorFeature.Unregister(this);
    }

    private void LateUpdate()
    {
        if (!_dirty)
            return;

        _dirty = false;
        RefreshNow();
    }

    internal void RequestRefresh()
    {
        _dirty = true;
    }

    internal bool ContainsPickup(Pickupable pickupable)
    {
        var storageRoot = StorageRoot;
        return storageRoot != null
            && pickupable != null
            && pickupable.transform != null
            && pickupable.transform.IsChildOf(storageRoot);
    }

    internal void ClearInterior()
    {
        if (_interior != null)
        {
            Object.Destroy(_interior);
            _interior = null;
        }

        if (_storage != null)
            LockerInteriorFeature.DestroyInterior(_storage);
    }

    private void Subscribe()
    {
        if (_subscribed || _storage == null || _storage.container == null)
            return;

        _storage.container.onAddItem += OnContainerChanged;
        _storage.container.onRemoveItem += OnContainerChanged;
        _subscribed = true;
    }

    private void Unsubscribe()
    {
        if (!_subscribed || _storage == null || _storage.container == null)
            return;

        _storage.container.onAddItem -= OnContainerChanged;
        _storage.container.onRemoveItem -= OnContainerChanged;
        _subscribed = false;
    }

    private void OnContainerChanged(InventoryItem item)
    {
        RequestRefresh();
    }

    private void RefreshNow()
    {
        if (_storage == null || !LockerInteriorFeature.IsEnabled || !LockerInteriorFeature.IsFullLocker(_storage))
        {
            ClearInterior();
            return;
        }

        try
        {
            _interior = LockerInteriorFeature.GetOrCreateInterior(_storage);
            RebuildInterior(_storage, _interior);
        }
        catch (Exception ex)
        {
            QoLLog.Error(Category.Locker, "LockerInterior refresh failed", ex);
        }
    }

    private void RebuildInterior(StorageContainer storage, GameObject interior)
    {
        ClearChildren(interior.transform);
        GatherItems(storage);

        if (_items.Count == 0)
            return;

        int width = Mathf.Max(1, storage.container?.sizeX ?? storage.width);
        int height = Mathf.Max(1, storage.container?.sizeY ?? storage.height);
        int capacity = Mathf.Max(1, width * height);
        int shelfCount = Mathf.Clamp(Mathf.CeilToInt(capacity / (float)BaselineItemsPerShelf), 1, MaxShelves);
        int itemsPerShelf = Mathf.Max(1, Mathf.CeilToInt(capacity / (float)shelfCount));
        float cellWidth = ShelfWidth / itemsPerShelf;

        int visibleCount = Mathf.Min(_items.Count, capacity);
        for (int i = 0; i < visibleCount; i++)
        {
            var item = _items[i];
            try
            {
                var dummy = LockerInteriorVisualFactory.CreateDummy(interior.transform, item);
                if (dummy == null)
                    continue;

                PositionDummy(dummy, i, shelfCount, itemsPerShelf, cellWidth, item.Count);
            }
            catch (Exception ex)
            {
                QoLLog.Debug(Category.Locker,
                    $"LockerInterior skipped {item.TechType}/{item.ClassId}: {ex.Message}");
            }
        }

        if (_items.Count > capacity)
            QoLLog.Debug(Category.Locker, $"LockerInterior visualized {capacity}/{_items.Count} locker entries");
    }

    private void GatherItems(StorageContainer storage)
    {
        _items.Clear();

        if (storage.container == null)
            return;

        foreach (InventoryItem item in storage.container)
        {
            var pickupable = item?.item;
            if (pickupable == null)
                continue;

            var source = pickupable.gameObject;
            if (source == null)
                continue;

            var techType = pickupable.GetTechType();
            var prefabId = source.GetComponent<PrefabIdentifier>()?.ClassId ?? "";
#if SUBNAUTICA
            int count = InventoryStackingFeature.IsEnabled ? Stack.CountOf(pickupable) : 1;
#else
            int count = 1;
#endif
            _items.Add(new StoredItemView(techType, prefabId, Mathf.Max(1, count), source));
        }

        _items.Sort(StoredItemView.Compare);
    }

    private static void PositionDummy(GameObject dummy, int index, int shelfCount, int itemsPerShelf, float cellWidth, int count)
    {
        int shelf = Mathf.Min(shelfCount - 1, index / itemsPerShelf);
        int slot = index % itemsPerShelf;
        float x = -((slot * cellWidth) - (ShelfWidth * 0.5f - cellWidth * 0.5f));
        float y = shelfCount == 1
            ? (ShelfTopY + ShelfBottomY) * 0.5f
            : Mathf.Lerp(ShelfTopY, ShelfBottomY, shelf / (float)(shelfCount - 1));

        var target = new Vector3(x, y, ShelfZ);
        dummy.SetActive(true);

        if (!TryGetLocalBounds(dummy, out var bounds) || IsTiny(bounds.size))
        {
            Object.Destroy(dummy);
            return;
        }

        float targetWidth = Mathf.Max(0.05f, cellWidth * CellWidthFill);
        float scale = Mathf.Min(
            targetWidth / Mathf.Max(0.001f, bounds.size.x),
            MaxItemHeight / Mathf.Max(0.001f, bounds.size.y),
            MaxItemDepth / Mathf.Max(0.001f, bounds.size.z));

        float unclampedScale = scale;
        scale = Mathf.Clamp(scale, MinItemScale, MaxItemScale);
        if (unclampedScale < 0.035f)
            QoLLog.Debug(Category.Locker, $"LockerInterior tiny fit scale {unclampedScale:0.####} for {dummy.name}");

        dummy.transform.localScale = Vector3.one * scale;
        dummy.transform.localPosition = target - bounds.center * scale + Vector3.up * bounds.extents.y * scale;

        // Stacked pickupables intentionally occupy one visual slot. Avoid
        // world-space text here: Subnautica's HUD text visibility is fragile,
        // and spawning TMP labels from locker visuals can bleed into survival
        // circle number display state.
    }

    private static bool TryGetLocalBounds(GameObject root, out Bounds bounds)
    {
        bounds = new Bounds(Vector3.zero, Vector3.zero);
        bool hasBounds = false;

        foreach (var meshFilter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (meshFilter == null || meshFilter.sharedMesh == null)
                continue;

            EncapsulateMeshBounds(root.transform, meshFilter.transform, meshFilter.sharedMesh.bounds, ref bounds, ref hasBounds);
        }

        if (hasBounds)
            return true;

        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == null)
                continue;

            var worldBounds = renderer.bounds;
            Encapsulate(root.transform.InverseTransformPoint(worldBounds.min), ref bounds, ref hasBounds);
            Encapsulate(root.transform.InverseTransformPoint(worldBounds.max), ref bounds, ref hasBounds);
            Encapsulate(root.transform.InverseTransformPoint(new Vector3(worldBounds.min.x, worldBounds.min.y, worldBounds.max.z)), ref bounds, ref hasBounds);
            Encapsulate(root.transform.InverseTransformPoint(new Vector3(worldBounds.min.x, worldBounds.max.y, worldBounds.min.z)), ref bounds, ref hasBounds);
            Encapsulate(root.transform.InverseTransformPoint(new Vector3(worldBounds.max.x, worldBounds.min.y, worldBounds.min.z)), ref bounds, ref hasBounds);
            Encapsulate(root.transform.InverseTransformPoint(new Vector3(worldBounds.min.x, worldBounds.max.y, worldBounds.max.z)), ref bounds, ref hasBounds);
            Encapsulate(root.transform.InverseTransformPoint(new Vector3(worldBounds.max.x, worldBounds.min.y, worldBounds.max.z)), ref bounds, ref hasBounds);
            Encapsulate(root.transform.InverseTransformPoint(new Vector3(worldBounds.max.x, worldBounds.max.y, worldBounds.min.z)), ref bounds, ref hasBounds);
        }

        return hasBounds;
    }

    private static void EncapsulateMeshBounds(Transform root, Transform meshTransform, Bounds meshBounds, ref Bounds bounds, ref bool hasBounds)
    {
        var min = meshBounds.min;
        var max = meshBounds.max;
        EncapsulateMeshPoint(root, meshTransform, new Vector3(min.x, min.y, min.z), ref bounds, ref hasBounds);
        EncapsulateMeshPoint(root, meshTransform, new Vector3(min.x, min.y, max.z), ref bounds, ref hasBounds);
        EncapsulateMeshPoint(root, meshTransform, new Vector3(min.x, max.y, min.z), ref bounds, ref hasBounds);
        EncapsulateMeshPoint(root, meshTransform, new Vector3(max.x, min.y, min.z), ref bounds, ref hasBounds);
        EncapsulateMeshPoint(root, meshTransform, new Vector3(min.x, max.y, max.z), ref bounds, ref hasBounds);
        EncapsulateMeshPoint(root, meshTransform, new Vector3(max.x, min.y, max.z), ref bounds, ref hasBounds);
        EncapsulateMeshPoint(root, meshTransform, new Vector3(max.x, max.y, min.z), ref bounds, ref hasBounds);
        EncapsulateMeshPoint(root, meshTransform, new Vector3(max.x, max.y, max.z), ref bounds, ref hasBounds);
    }

    private static void EncapsulateMeshPoint(Transform root, Transform meshTransform, Vector3 meshPoint, ref Bounds bounds, ref bool hasBounds)
    {
        Encapsulate(root.InverseTransformPoint(meshTransform.TransformPoint(meshPoint)), ref bounds, ref hasBounds);
    }

    private static void Encapsulate(Vector3 point, ref Bounds bounds, ref bool hasBounds)
    {
        if (!hasBounds)
        {
            bounds = new Bounds(point, Vector3.zero);
            hasBounds = true;
        }
        else
        {
            bounds.Encapsulate(point);
        }
    }

    private static bool IsTiny(Vector3 size)
    {
        return size.x < 0.0001f && size.y < 0.0001f && size.z < 0.0001f;
    }

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
            Object.Destroy(parent.GetChild(i).gameObject);
    }

}

internal readonly struct StoredItemView
{
    public readonly TechType TechType;
    public readonly string ClassId;
    public readonly int Count;
    public readonly GameObject Source;

    public StoredItemView(TechType techType, string classId, int count, GameObject source)
    {
        TechType = techType;
        ClassId = classId ?? "";
        Count = count;
        Source = source;
    }

    public static int Compare(StoredItemView a, StoredItemView b)
    {
        int techCompare = ((int)a.TechType).CompareTo((int)b.TechType);
        return techCompare != 0
            ? techCompare
            : string.Compare(a.ClassId, b.ClassId, StringComparison.Ordinal);
    }
}

internal static class LockerInteriorVisualFactory
{
    public static GameObject? CreateDummy(Transform parent, StoredItemView item)
    {
        if (item.Source == null)
            return null;

        var dummy = new GameObject($"LockerInterior_{item.TechType}_{item.ClassId}");
        dummy.SetActive(false);
        dummy.transform.SetParent(parent, false);
        dummy.transform.localRotation = Quaternion.identity;
        dummy.transform.localScale = Vector3.one;
        dummy.AddComponent<LockerInteriorDummyData>().Initialize(item.TechType, item.ClassId, item.Count);

        int rendererCount = CopyRenderers(item.Source.transform, dummy.transform);
        if (rendererCount == 0)
        {
            Object.Destroy(dummy);
            return null;
        }

        return dummy;
    }

    private static int CopyRenderers(Transform sourceRoot, Transform targetRoot)
    {
        int count = 0;
        foreach (var renderer in sourceRoot.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == null)
                continue;

            GameObject? visual = null;
            if (renderer is MeshRenderer meshRenderer)
                visual = CopyMeshRenderer(sourceRoot, meshRenderer, targetRoot);
            else if (renderer is SkinnedMeshRenderer skinnedRenderer)
                visual = CopySkinnedRenderer(sourceRoot, skinnedRenderer, targetRoot);

            if (visual != null)
                count++;
        }

        return count;
    }

    private static GameObject? CopyMeshRenderer(Transform sourceRoot, MeshRenderer sourceRenderer, Transform targetRoot)
    {
        var sourceFilter = sourceRenderer.GetComponent<MeshFilter>();
        if (sourceFilter == null || sourceFilter.sharedMesh == null)
            return null;

        var visual = CreateVisualNode(sourceRoot, sourceRenderer.transform, targetRoot);
        visual.AddComponent<MeshFilter>().sharedMesh = sourceFilter.sharedMesh;
        CopyRendererSettings(sourceRenderer, visual.AddComponent<MeshRenderer>());
        return visual;
    }

    private static GameObject? CopySkinnedRenderer(Transform sourceRoot, SkinnedMeshRenderer sourceRenderer, Transform targetRoot)
    {
        if (sourceRenderer.sharedMesh == null)
            return null;

        var visual = CreateVisualNode(sourceRoot, sourceRenderer.transform, targetRoot);
        var baked = new Mesh
        {
            name = "InferiusQoL_LockerInterior_BakedMesh",
            hideFlags = HideFlags.DontSave
        };
        sourceRenderer.BakeMesh(baked);
        visual.AddComponent<MeshFilter>().sharedMesh = baked;
        CopyRendererSettings(sourceRenderer, visual.AddComponent<MeshRenderer>());
        visual.AddComponent<LockerInteriorBakedMesh>().Mesh = baked;
        return visual;
    }

    private static GameObject CreateVisualNode(Transform sourceRoot, Transform source, Transform targetRoot)
    {
        var visual = new GameObject(source.name + "_Visual");
        visual.transform.SetParent(targetRoot, false);
        visual.transform.localPosition = sourceRoot.InverseTransformPoint(source.position);
        visual.transform.localRotation = Quaternion.Inverse(sourceRoot.rotation) * source.rotation;
        visual.transform.localScale = Divide(source.lossyScale, sourceRoot.lossyScale);
        return visual;
    }

    private static void CopyRendererSettings(Renderer source, Renderer target)
    {
        var materials = CloneMaterials(source.sharedMaterials);
        target.sharedMaterials = materials;
        if (materials.Length > 0)
            target.gameObject.AddComponent<LockerInteriorMaterialCopies>().Materials = materials;

        target.enabled = source.enabled;
        target.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        target.receiveShadows = false;
        target.lightProbeUsage = source.lightProbeUsage;
        target.reflectionProbeUsage = source.reflectionProbeUsage;
        ApplySkyApplier(source, target.gameObject, target);
    }

    private static Material[] CloneMaterials(Material[] sourceMaterials)
    {
        if (sourceMaterials == null || sourceMaterials.Length == 0)
            return Array.Empty<Material>();

        var result = new Material[sourceMaterials.Length];
        for (int i = 0; i < sourceMaterials.Length; i++)
        {
            var source = sourceMaterials[i];
            if (source == null)
                continue;

            var material = new Material(source)
            {
                name = source.name + "_LockerInterior",
                hideFlags = HideFlags.DontSave
            };

            result[i] = material;
        }

        return result;
    }

    private static void ApplySkyApplier(Renderer source, GameObject targetObject, Renderer renderer)
    {
        if (targetObject == null || renderer == null)
            return;

        try
        {
            var sourceSkyApplier = source != null ? source.GetComponentInParent<SkyApplier>() : null;
            var skyApplier = targetObject.AddComponent<SkyApplier>();
            skyApplier.anchorSky = sourceSkyApplier != null ? sourceSkyApplier.anchorSky : Skies.BaseInterior;
            skyApplier.customSkyPrefab = sourceSkyApplier != null ? sourceSkyApplier.customSkyPrefab : null;
            skyApplier.dynamic = sourceSkyApplier == null || sourceSkyApplier.dynamic;
            skyApplier.emissiveFromPower = sourceSkyApplier != null && sourceSkyApplier.emissiveFromPower;
            skyApplier.renderers = new[] { renderer };
            targetObject.AddComponent<LockerInteriorSkyRefresh>().Initialize(skyApplier);
        }
        catch (Exception ex)
        {
            QoLLog.Trace(Category.Locker, $"LockerInterior SkyApplier setup skipped: {ex.Message}");
        }
    }

    internal static void ApplyBrightness(Renderer[]? renderers)
    {
        if (renderers == null)
            return;

        foreach (var renderer in renderers)
            ApplyBrightness(renderer);
    }

    private static void ApplyBrightness(Renderer renderer)
    {
        if (renderer == null)
            return;

        float multiplier = Mathf.Clamp(InferiusConfig.Instance.LockerInteriorBrightnessPercent, 50, 200) / 100f;
        if (Mathf.Approximately(multiplier, 1f))
            return;

        foreach (var material in renderer.sharedMaterials)
            ApplyBrightness(material, multiplier);
    }

    private static void ApplyBrightness(Material material, float multiplier)
    {
        if (material == null)
            return;

        BoostColor(material, "_Color", multiplier);
        BoostColor(material, "_SpecColor", Mathf.Lerp(1f, multiplier, 0.35f));
        BoostGlow(material, multiplier);
    }

    private static void BoostColor(Material material, string property, float multiplier)
    {
        if (!material.HasProperty(property))
            return;

        var color = material.GetColor(property);
        color.r = Mathf.Clamp01(color.r * multiplier);
        color.g = Mathf.Clamp01(color.g * multiplier);
        color.b = Mathf.Clamp01(color.b * multiplier);
        material.SetColor(property, color);
    }

    private static void BoostGlow(Material material, float multiplier)
    {
        if (multiplier <= 1f)
            return;

        var baseColor = material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
        var glowColor = new Color(
            Mathf.Clamp01(baseColor.r * (multiplier - 1f)),
            Mathf.Clamp01(baseColor.g * (multiplier - 1f)),
            Mathf.Clamp01(baseColor.b * (multiplier - 1f)),
            baseColor.a);

        if (material.HasProperty("_EmissionColor"))
        {
            var emission = material.GetColor("_EmissionColor");
            if (IsDark(emission))
                emission = glowColor;
            else
                emission = new Color(
                    Mathf.Clamp01(emission.r * multiplier),
                    Mathf.Clamp01(emission.g * multiplier),
                    Mathf.Clamp01(emission.b * multiplier),
                    emission.a);

            material.SetColor("_EmissionColor", emission);
            material.EnableKeyword("_EMISSION");
        }

        if (material.HasProperty("_GlowColor"))
            material.SetColor("_GlowColor", glowColor);

        if (material.HasProperty("_GlowStrength"))
            material.SetFloat("_GlowStrength", Mathf.Max(material.GetFloat("_GlowStrength"), multiplier - 1f));
    }

    private static bool IsDark(Color color)
    {
        return color.r + color.g + color.b < 0.001f;
    }

    private static Vector3 Divide(Vector3 value, Vector3 divisor)
    {
        return new Vector3(
            divisor.x == 0f ? value.x : value.x / divisor.x,
            divisor.y == 0f ? value.y : value.y / divisor.y,
            divisor.z == 0f ? value.z : value.z / divisor.z);
    }
}

internal sealed class LockerInteriorDummyData : MonoBehaviour
{
    public TechType TechType { get; private set; }
    public string ClassId { get; private set; } = "";
    public int Count { get; private set; }

    public void Initialize(TechType techType, string classId, int count)
    {
        TechType = techType;
        ClassId = classId ?? "";
        Count = Mathf.Max(1, count);
    }
}

internal sealed class LockerInteriorBakedMesh : MonoBehaviour
{
    public Mesh? Mesh;

    private void OnDestroy()
    {
        if (Mesh != null)
            Object.Destroy(Mesh);
    }
}

internal sealed class LockerInteriorMaterialCopies : MonoBehaviour
{
    public Material[]? Materials;

    private void OnDestroy()
    {
        if (Materials == null)
            return;

        foreach (var material in Materials)
        {
            if (material != null)
                Object.Destroy(material);
        }
    }
}

internal sealed class LockerInteriorSkyRefresh : MonoBehaviour
{
    private SkyApplier? _skyApplier;
    private bool _refreshed;

    public void Initialize(SkyApplier skyApplier)
    {
        _skyApplier = skyApplier;
    }

    private void Start()
    {
        Refresh();
    }

    private void LateUpdate()
    {
        if (!_refreshed)
            Refresh();
    }

    private void Refresh()
    {
        if (_skyApplier == null)
            return;

        _refreshed = true;
        try
        {
            _skyApplier.SetSky(_skyApplier.anchorSky);
            _skyApplier.DebugRefreshSky();
            LockerInteriorVisualFactory.ApplyBrightness(_skyApplier.renderers);
        }
        catch (Exception ex)
        {
            QoLLog.Trace(Category.Locker, $"LockerInterior SkyApplier refresh skipped: {ex.Message}");
        }
    }
}

[HarmonyPatch(typeof(StorageContainer), nameof(StorageContainer.Awake))]
internal static class StorageContainer_Awake_LockerInterior_Patch
{
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Low)]
    private static void Postfix(StorageContainer __instance)
    {
        LockerInteriorFeature.AttachOrRefresh(__instance);
    }
}
