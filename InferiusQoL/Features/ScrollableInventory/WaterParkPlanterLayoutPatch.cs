#nullable enable
namespace InferiusQoL.Features.ScrollableInventory;

using HarmonyLib;
using InferiusQoL.Config;
using UnityEngine;
using UnityEngine.UI;

internal static class WaterParkPlanterLayout
{
    private const string InventoryScrollObjectName = "InferiusQoL_ScrollableInventory";
    private const string ScrollObjectName = "InferiusQoL_WaterParkPlanterScroll";
    private const int HorizontalGap = 28;
    private const int VerticalGap = uGUI_ItemsContainer.CellHeight;

    private static readonly SavedTransform[] Saved = new SavedTransform[2];
    private static SavedTransform _savedInventory;
    private static RectTransform? _savedInventoryTransform;
    private static bool _hasSavedLayout;
    private static GameObject? _scrollObject;
    private static RectTransform? _scrollContent;

    internal static void Apply(uGUI_InventoryTab tab)
    {
        Restore(tab);

        if (Plugin.HasAdvancedInventory) return;
        if (!IsLargeRoomWaterParkPlanterStorage()) return;
        if (tab.torpedoStorage == null || tab.torpedoStorage.Length < 2) return;

        var top = tab.torpedoStorage[0];
        var bottom = tab.torpedoStorage[1];
        if (!IsUsable(top) || !IsUsable(bottom)) return;

        Save(top, bottom);
        _hasSavedLayout = true;

        var topRect = top.rectTransform;
        var bottomRect = bottom.rectTransform;
        var inventoryRoot = GetInventoryLayoutRoot(tab.inventory.rectTransform);
        var totalHeight = topRect.sizeDelta.y + bottomRect.sizeDelta.y + VerticalGap;
        var totalWidth = Mathf.Max(topRect.sizeDelta.x, bottomRect.sizeDelta.x);
        CenterLayout(inventoryRoot, topRect, totalWidth);
        var stackPosition = GetStorageStackPosition(inventoryRoot, topRect, totalWidth);
        var visibleRows = Mathf.Clamp(
            InferiusConfig.Instance.ScrollableInventoryMaxVisibleRows,
            4,
            16);
        var visibleHeight = visibleRows * uGUI_ItemsContainer.CellHeight;
        var needsScroll = totalHeight > visibleHeight;
        var parent = topRect.parent;

        if (needsScroll)
        {
            parent = CreateScrollGroup(topRect, totalWidth, visibleHeight, totalHeight, stackPosition);
            if (parent == null) return;
            stackPosition = Vector2.zero;
        }

        StackContainer(topRect, parent, stackPosition);
        StackContainer(bottomRect, parent, stackPosition + new Vector2(0f, -(topRect.sizeDelta.y + VerticalGap)));
    }

    internal static void Restore(uGUI_InventoryTab tab)
    {
        if (!_hasSavedLayout) return;
        if (tab.torpedoStorage == null || tab.torpedoStorage.Length < 2) return;

        for (var i = 0; i < 2; i++)
        {
            var view = tab.torpedoStorage[i];
            if (view?.rectTransform == null) continue;
            Saved[i].Restore(view.rectTransform);
        }

        if (_savedInventoryTransform != null)
            _savedInventory.Restore(_savedInventoryTransform);

        if (_scrollObject != null)
            Object.Destroy(_scrollObject);

        _savedInventoryTransform = null;
        _scrollObject = null;
        _scrollContent = null;
        _hasSavedLayout = false;
    }

    private static bool IsUsable(uGUI_ItemsContainer? view)
    {
        return view != null
            && view.container != null
            && view.rectTransform != null
            && view.gameObject.activeInHierarchy;
    }

    private static bool IsLargeRoomWaterParkPlanterStorage()
    {
        var inventory = Inventory.main;
        if (inventory == null || inventory.GetUsedStorageCount() != 2)
            return false;

        var left = inventory.GetUsedStorage(0) as ItemsContainer;
        var right = inventory.GetUsedStorage(1) as ItemsContainer;
        if (left == null || right == null)
            return false;

        foreach (var planter in Resources.FindObjectsOfTypeAll<LargeRoomWaterParkPlanter>())
        {
            if (planter == null || string.IsNullOrEmpty(planter.gameObject.scene.name))
                continue;
            if (planter.leftPlanter == null || planter.rightPlanter == null)
                continue;

            var leftContainer = planter.leftPlanter.storageContainer?.container;
            var rightContainer = planter.rightPlanter.storageContainer?.container;
            if (ReferenceEquals(left, leftContainer) && ReferenceEquals(right, rightContainer))
                return true;
        }

        return false;
    }

    private static void Save(uGUI_ItemsContainer top, uGUI_ItemsContainer bottom)
    {
        Saved[0] = new SavedTransform(top.rectTransform);
        Saved[1] = new SavedTransform(bottom.rectTransform);
    }

    private static RectTransform GetInventoryLayoutRoot(RectTransform inventoryRect)
    {
        for (var current = inventoryRect; current.parent is RectTransform parent; current = parent)
        {
            if (parent.gameObject.name == InventoryScrollObjectName)
                return parent;
        }

        return inventoryRect;
    }

    private static void CenterLayout(
        RectTransform inventoryRoot,
        RectTransform storageRect,
        float stackWidth)
    {
        var parent = storageRect.parent as RectTransform;
        if (parent == null || inventoryRoot.parent != parent) return;

        _savedInventory = new SavedTransform(inventoryRoot);
        _savedInventoryTransform = inventoryRoot;

        var inventoryCorners = GetLocalCorners(parent, inventoryRoot);
        var inventoryLeft = Mathf.Min(inventoryCorners[0].x, inventoryCorners[1].x);
        var inventoryRight = Mathf.Max(inventoryCorners[2].x, inventoryCorners[3].x);
        var inventoryWidth = inventoryRight - inventoryLeft;
        var currentCenterX = (inventoryLeft + inventoryRight) * 0.5f;
        var groupWidth = inventoryWidth + HorizontalGap + stackWidth;
        var desiredCenterX = parent.rect.center.x - groupWidth * 0.5f + inventoryWidth * 0.5f;
        var offset = desiredCenterX - currentCenterX;

        inventoryRoot.anchoredPosition += new Vector2(offset, 0f);
    }

    private static RectTransform? CreateScrollGroup(
        RectTransform source,
        float width,
        float visibleHeight,
        float totalHeight,
        Vector2 position)
    {
        _scrollObject = new GameObject(ScrollObjectName, typeof(RectTransform), typeof(RectMask2D), typeof(ScrollRect));
        _scrollObject.layer = source.gameObject.layer;

        var scrollTransform = (RectTransform)_scrollObject.transform;
        scrollTransform.SetParent(source.parent, false);
        scrollTransform.SetSiblingIndex(source.GetSiblingIndex());
        scrollTransform.pivot = new Vector2(0.5f, 1f);
        scrollTransform.anchorMin = new Vector2(0.5f, 1f);
        scrollTransform.anchorMax = new Vector2(0.5f, 1f);
        scrollTransform.anchoredPosition = position;
        scrollTransform.sizeDelta = new Vector2(width, visibleHeight);

        var contentObject = new GameObject("Content", typeof(RectTransform));
        contentObject.layer = source.gameObject.layer;
        _scrollContent = (RectTransform)contentObject.transform;
        _scrollContent.SetParent(scrollTransform, false);
        _scrollContent.pivot = new Vector2(0.5f, 1f);
        _scrollContent.anchorMin = new Vector2(0.5f, 1f);
        _scrollContent.anchorMax = new Vector2(0.5f, 1f);
        _scrollContent.anchoredPosition = Vector2.zero;
        _scrollContent.sizeDelta = new Vector2(width, totalHeight);

        var scrollRect = _scrollObject.GetComponent<ScrollRect>();
        scrollRect.content = _scrollContent;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = uGUI_ItemsContainer.CellHeight;
        scrollRect.verticalNormalizedPosition = 1f;

        return _scrollContent;
    }

    private static Vector2 GetStorageStackPosition(
        RectTransform inventoryRect,
        RectTransform storageRect,
        float stackWidth)
    {
        var parent = storageRect.parent as RectTransform;
        if (parent == null) return storageRect.anchoredPosition;

        var inventoryCorners = GetLocalCorners(parent, inventoryRect);
        var storageCorners = GetLocalCorners(parent, storageRect);
        var parentRect = parent.rect;
        var inventoryRight = Mathf.Max(inventoryCorners[2].x, inventoryCorners[3].x);
        var storageTop = Mathf.Max(storageCorners[1].y, storageCorners[2].y);
        var centerX = inventoryRight + HorizontalGap + stackWidth * 0.5f;
        return new Vector2(centerX - parentRect.center.x, storageTop - parentRect.yMax);
    }

    private static Vector3[] GetLocalCorners(RectTransform parent, RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        for (var i = 0; i < corners.Length; i++)
        {
            corners[i] = parent.InverseTransformPoint(corners[i]);
        }
        return corners;
    }

    private static void StackContainer(RectTransform rect, Transform parent, Vector2 position)
    {
        rect.SetParent(parent, false);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.anchoredPosition = position;
    }

    private readonly struct SavedTransform
    {
        private readonly Transform? _parent;
        private readonly int _siblingIndex;
        private readonly Vector2 _pivot;
        private readonly Vector2 _anchorMin;
        private readonly Vector2 _anchorMax;
        private readonly Vector2 _anchoredPosition;

        public SavedTransform(RectTransform transform)
        {
            _parent = transform.parent;
            _siblingIndex = transform.GetSiblingIndex();
            _pivot = transform.pivot;
            _anchorMin = transform.anchorMin;
            _anchorMax = transform.anchorMax;
            _anchoredPosition = transform.anchoredPosition;
        }

        public void Restore(RectTransform transform)
        {
            if (_parent != null)
            {
                transform.SetParent(_parent, false);
                transform.SetSiblingIndex(_siblingIndex);
            }

            transform.pivot = _pivot;
            transform.anchorMin = _anchorMin;
            transform.anchorMax = _anchorMax;
            transform.anchoredPosition = _anchoredPosition;
        }
    }
}

[HarmonyPatch(typeof(uGUI_InventoryTab), nameof(uGUI_InventoryTab.OnOpenPDA))]
internal static class WaterParkPlanterLayout_OnOpenPDA_Patch
{
    [HarmonyPostfix]
    private static void Postfix(uGUI_InventoryTab __instance)
    {
        WaterParkPlanterLayout.Apply(__instance);
    }
}

[HarmonyPatch(typeof(uGUI_InventoryTab), nameof(uGUI_InventoryTab.OnClosePDA))]
internal static class WaterParkPlanterLayout_OnClosePDA_Patch
{
    [HarmonyPrefix]
    private static void Prefix(uGUI_InventoryTab __instance)
    {
        WaterParkPlanterLayout.Restore(__instance);
    }
}
