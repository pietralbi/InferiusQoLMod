namespace InferiusQoL.Features.MobileResourceScanner;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using InferiusQoL.Assets;
using InferiusQoL.Config;
using InferiusQoL.Features.Audio;
using InferiusQoL.Logging;
using InferiusQoL.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UWE;

internal static class MobileResourceScannerFeature
{
    private enum ScannerSource
    {
        Handheld,
        VehicleModule
    }

    private sealed class ScannerVehicleContext
    {
        internal ScannerVehicleContext(Vehicle vehicle)
        {
            Vehicle = vehicle;
        }

#if BELOWZERO
        internal ScannerVehicleContext(SeaTruckMotor seatruck)
        {
            Seatruck = seatruck;
        }
#endif

        internal Vehicle? Vehicle { get; }
#if BELOWZERO
        internal SeaTruckMotor? Seatruck { get; }
#endif

        internal GameObject GameObject => Vehicle != null
            ? Vehicle.gameObject
#if BELOWZERO
            : Seatruck!.gameObject
#else
            : null!
#endif
            ;

        internal Vector3 Position => GameObject.transform.position;

        internal TechType IconTechType
        {
            get
            {
#if BELOWZERO
                if (Seatruck != null) return TechType.SeaTruck;
#endif
#if SUBNAUTICA
                if (Vehicle is SeaMoth) return TechType.Seamoth;
#endif
                return Vehicle is Exosuit ? TechType.Exosuit : TechType.Scanner;
            }
        }

        internal bool HasEnoughEnergy(float amount)
        {
            if (Vehicle != null)
                return Vehicle.HasEnoughEnergy(amount);
#if BELOWZERO
            return Seatruck?.relay != null && Seatruck.relay.GetPower() >= amount;
#else
            return false;
#endif
        }

        internal bool ConsumeEnergy(float amount)
        {
            if (Vehicle != null)
                return Vehicle.ConsumeEnergy(amount);
#if BELOWZERO
            if (Seatruck?.relay == null || Seatruck.relay.GetPower() < amount)
                return false;
            Seatruck.relay.ConsumeEnergy(amount, out _);
            return true;
#else
            return false;
#endif
        }
    }

    private const float ScannerBasePowerConsumptionPerSecond = 0.15f;
    private const float MinimumVehicleEnergy = 0.01f;
    private const int MenuWidth = 820;
    private const int MenuHeight = 720;
    private const int TileColumns = 4;
    private const int TileWidth = 178;
    private const int TileHeight = 98;
    private const int TileSpacing = 10;
    private const float ModulePulseVolume = 0.15f;
    private const int VehicleHudSize = 58;

    private static readonly Color PanelColor = new Color(0.02f, 0.07f, 0.09f, 0.92f);
    private static readonly Color HeaderColor = new Color(0.04f, 0.22f, 0.27f, 0.88f);
    private static readonly Color ScrollColor = new Color(0.0f, 0.03f, 0.04f, 0.38f);
    private static readonly Color DividerColor = new Color(0.45f, 0.82f, 0.88f, 0.55f);
    private static readonly Color MutedTextColor = new Color(0.72f, 0.88f, 0.9f, 0.86f);
    private static readonly Color BrightTextColor = new Color(0.92f, 1f, 1f, 0.98f);
    private static readonly Color VehicleHudOuterRingColor = new Color(0.82f, 1f, 1f, 0.95f);
    private static readonly Color VehicleHudRingColor = new Color(1f, 0.55f, 0.05f, 0.96f);
    private static readonly Color VehicleHudTextColor = new Color(0.96f, 1f, 1f, 0.98f);
    private static readonly List<TechType> NearbyTechTypeBuffer = new List<TechType>();
    private static Sprite? VehicleHudOuterRingSprite;
    private static Sprite? VehicleHudRingSprite;

    internal static GameObject? MenuGameObject { get; private set; }
    private static GameObject? VehicleScannerHudGameObject;
    private static TextMeshProUGUI? VehicleScannerHudCountText;

    private static TechType _scannerTechType = TechType.None;
    private static string _scannerTechName = "None";
    private static TechType _moduleTechType = TechType.None;
    private static string _moduleTechName = "None";
    private static bool _closingMenu;
    private static int _scannerSelectionVersion;
    private static int _moduleSelectionVersion;
    private static ScannerVehicleContext? _cachedVehicleContext;
    private static int _displayedVehicleTargetCount = int.MinValue;

    private static InferiusConfig Config => InferiusConfig.Instance;

    internal static bool Enabled => Config.MobileResourceScannerEnabled;

    internal static bool IsMenuOpen => MenuGameObject != null;

    internal static void Init()
    {
        RestoreCurrentResource();
        ScannerModuleAudio.Init();
        QoLLog.Info(Category.MobileScanner, $"Mobile Resource Scanner initialized; scanner={_scannerTechName}, module={_moduleTechName}");
    }

    internal static void Update()
    {
        UpdateVehicleScannerHud();

        var player = Player.main;
        if (!Enabled || player?.GetPDA()?.isInUse != false || IsPlayerPilotingVehicle(player) || !IsMenuHotkeyDown())
        {
            return;
        }

        if (MenuGameObject != null)
        {
            if (!ShouldIgnoreMenuToggleForUiClick())
            {
                CloseMenu();
                GameInput.ClearInput();
            }

            return;
        }

        if (FPSInputModule.current?.lastGroup != null)
            return;

        ShowMenu();
    }

    internal static void SetCurrentResource(TechType techType)
    {
        SetCurrentResource(ScannerSource.Handheld, techType);
    }

    internal static void SetModuleCurrentResource(TechType techType)
    {
        SetCurrentResource(ScannerSource.VehicleModule, techType);
    }

    private static int ResolveMobileSource()
    {
        if (!Enabled)
            return 0;

        if (TryGetPilotedVehicleWithModule(out var vehicle) && vehicle != null)
        {
            if (_moduleTechType == TechType.None || !vehicle.HasEnoughEnergy(MinimumVehicleEnergy))
                return 0;

            return 2;
        }

        if (_scannerTechType == TechType.None || !CanUseHeldScannerSource())
            return 0;

        return 1;
    }

    internal static MobileScannerTrackerState GetTrackerState(uGUI_ResourceTracker tracker)
    {
        var state = MobileScannerTrackerState.Get(tracker);
        if (state.CheckedFrame == Time.frameCount) return state;
        state.CheckedFrame = Time.frameCount;
        int source = ResolveMobileSource();
        var type = source == 2 ? _moduleTechType : source == 1 ? _scannerTechType : TechType.None;
        int version = source == 2 ? _moduleSelectionVersion : _scannerSelectionVersion;
        state.Observe(source, type, version, Enabled, Time.time, Config.MobileResourceScannerHighlightLingerSeconds);
        return state;
    }

    internal static int GetScannerCountFallback(int count, uGUI_ResourceTracker tracker)
    {
        if (!Enabled || count > 0)
            return count;

        var state = GetTrackerState(tracker);
        return state.Source != 0 || state.IsLingering(Enabled, Time.time) ? 1 : 0;
    }

    internal static void GatherMobileNodes(uGUI_ResourceTracker tracker, HashSet<ResourceTrackerDatabase.ResourceInfo> nodes, List<TechType> techTypes)
    {
        var camera = MainCamera.camera;
        if (camera == null)
            return;

        var state = GetTrackerState(tracker);
        var source = state.Source == 2 ? ScannerSource.VehicleModule : ScannerSource.Handheld;
        var currentTechType = state.TechType;
        if (currentTechType == TechType.None)
            return;

        if (state.LastScanSource != state.Source || state.LastScanTechType != currentTechType
            || state.LastScanVersion != state.SelectionVersion)
        {
            nodes.Clear();
            state.LastScanSource = state.Source;
            state.LastScanTechType = currentTechType;
            state.LastScanVersion = state.SelectionVersion;
        }

        techTypes.Clear();
        if (!TryConsumeScannerEnergy(source, state, out var powerDrawn))
            return;

        var position = camera.transform.position;
        var range = GetRangeMeters(source);
        var buffer = state.ScanBuffer;
        buffer.Clear();
        ResourceTrackerDatabase.GetNodes(position, range, currentTechType, buffer);
        state.ApplyTargetLimit(buffer, nodes, Mathf.Clamp(Config.MobileResourceScannerMaxTargets, 10, 500));
        buffer.Clear();
        if (source == ScannerSource.VehicleModule && powerDrawn)
        {
            PlayVehicleModuleScanPulse();
        }

        if (source == ScannerSource.VehicleModule)
        {
            state.VehicleTargetCount = nodes.Count;
        }

        state.VisibleUntil = Time.time + Mathf.Max(0, Config.MobileResourceScannerHighlightLingerSeconds);
        state.SetMobileSchedule(tracker, GetIntervalSeconds(source));
    }

    internal static void ShowMenu()
    {
        ShowMenu(ScannerSource.Handheld, requireHeldScanner: true);
    }

    private static void ShowMenuFromVehicle(ScannerVehicleContext vehicle)
    {
        if (!Enabled)
            return;

        if (!vehicle.HasEnoughEnergy(MinimumVehicleEnergy))
        {
            ErrorMessage.AddWarning(L.Get("InferiusQoL.MobileScanner.VehicleBatteryDepleted"));
            return;
        }

        ShowMenu(ScannerSource.VehicleModule, requireHeldScanner: false);
    }

    private static void ShowMenu(ScannerSource source, bool requireHeldScanner)
    {
        if (!Enabled)
            return;

        if (requireHeldScanner && !TryGetHeldScanner(out _))
        {
            return;
        }

        CloseMenu();

        MenuGameObject = new GameObject("InferiusMobileResourceScannerMenu");
        MenuGameObject.transform.SetParent(uGUI.main.hud.transform, false);
        var rootRect = MenuGameObject.AddComponent<RectTransform>();
        SetupRect(rootRect, new Vector2(MenuWidth, MenuHeight), Vector2.zero);

        var panel = CreatePanel(MenuGameObject.transform, "Panel", new Vector2(MenuWidth, MenuHeight), Vector2.zero, PanelColor);
        var panelImage = panel.GetComponent<Image>();
        panelImage.raycastTarget = true;

        var menu = MenuGameObject.AddComponent<MobileResourceScannerMenu>();
        menu.Select();

        CreatePanel(panel.transform, "HeaderBand", new Vector2(MenuWidth, 82), new Vector2(0, 319), HeaderColor);
        CreateIcon(panel.transform, "ScannerIcon", GetMenuSourceIcon(source), new Vector2(56, 56), new Vector2(-358, 322), new Color(0.8f, 1f, 1f, 0.92f));
        CreateText(panel.transform, "Title", L.Get("InferiusMobileResourceScanner"), 26f, FontStyles.Bold, TextAlignmentOptions.Left, BrightTextColor, new Vector2(420, 36), new Vector2(-88, 337));
        CreateText(panel.transform, "Subtitle", L.Get("InferiusQoL.MobileScanner.Subtitle"), 14f, FontStyles.Normal, TextAlignmentOptions.Left, MutedTextColor, new Vector2(420, 26), new Vector2(-88, 307));

        CreateText(panel.transform, "ActiveLabel", L.Get("InferiusQoL.MobileScanner.Tracking", GetCurrentTechName(source)), 15f, FontStyles.Bold, TextAlignmentOptions.Right, BrightTextColor, new Vector2(260, 30), new Vector2(258, 330));
        var rangeMeters = GetRangeMeters(source);
        var intervalSeconds = GetIntervalSeconds(source);
        CreateText(panel.transform, "RangeLabel", L.Get("InferiusQoL.MobileScanner.RangeRefresh", rangeMeters, intervalSeconds), 12f, FontStyles.Normal, TextAlignmentOptions.Right, MutedTextColor, new Vector2(260, 24), new Vector2(258, 306));
        CreatePanel(panel.transform, "Divider", new Vector2(MenuWidth - 64, 2), new Vector2(0, 274), DividerColor);

        var input = CreateFilterInput(panel.transform, new Vector2(MenuWidth - 120, 48), new Vector2(0, 231));

        var techs = GetAvailableTechTypes(source);

        techs.Insert(0, TechType.None);

        var scrollObject = CreatePanel(panel.transform, "ScrollView", new Vector2(MenuWidth - 88, 498), new Vector2(0, -38), ScrollColor);
        var scrollRectTransform = scrollObject.GetComponent<RectTransform>();

        var viewport = CreatePanel(scrollObject.transform, "Viewport", scrollRectTransform.sizeDelta, Vector2.zero, new Color(1f, 1f, 1f, 0.02f));
        var viewportRect = viewport.GetComponent<RectTransform>();
        viewport.AddComponent<Mask>().showMaskGraphic = false;

        var gridContent = new GameObject("ResourceGrid");
        gridContent.transform.SetParent(viewport.transform, false);
        var gridRect = gridContent.AddComponent<RectTransform>();
        gridRect.anchorMin = new Vector2(0f, 1f);
        gridRect.anchorMax = new Vector2(0f, 1f);
        gridRect.pivot = new Vector2(0f, 1f);
        gridRect.anchoredPosition = new Vector2(18f, -18f);
        gridRect.sizeDelta = new Vector2(MenuWidth - 124, CalculateGridHeight(techs.Count));

        var layout = gridContent.AddComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(TileWidth, TileHeight);
        layout.spacing = new Vector2(TileSpacing, TileSpacing);
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = TileColumns;

        var scannerGrid = gridContent.AddComponent<MobileResourceScannerGrid>();
        scannerGrid.Columns = TileColumns;

        var scrollRect = scrollObject.AddComponent<ScrollRect>();
        scrollRect.content = gridRect;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.horizontal = false;
        scrollRect.viewport = viewportRect;
        scrollRect.scrollSensitivity = 48f;

        foreach (var techType in techs)
        {
            var buttonObject = CreateResourceTile(gridContent.transform, scannerGrid, techType, source);
            SetupButton(buttonObject, techType, source);
        }

        scrollRect.verticalNormalizedPosition = 1;
        scrollRect.horizontalNormalizedPosition = 0;

        var textInput = input.GetComponentInChildren<TMP_InputField>();
        if (textInput != null)
        {
            textInput.text = "";
            textInput.onValueChanged = new TMP_InputField.OnChangeEvent();
            textInput.onValueChanged.AddListener(value => FilterMenuEntries(gridContent, value));
        }

        scannerGrid.RefreshVisibleItems();
        scannerGrid.SelectFirstItem();
        GamepadInputModule.current?.SetCurrentGrid(scannerGrid);
    }

    internal static void CloseMenu()
    {
        if (MenuGameObject == null)
            return;

        try
        {
            _closingMenu = true;
            var menu = MenuGameObject.GetComponent<MobileResourceScannerMenu>();
            if (menu != null)
                menu.Deselect();

            UnityEngine.Object.Destroy(MenuGameObject);
            MenuGameObject = null;
        }
        finally
        {
            _closingMenu = false;
        }
    }

    internal static void OnMenuDeselected()
    {
        if (_closingMenu || MenuGameObject == null)
            return;

        CloseMenu();
    }

    private static void RestoreCurrentResource()
    {
        if (!Enum.TryParse(Config.MobileResourceScannerCurrentResource, out TechType scannerTechType))
            scannerTechType = TechType.None;

        if (!Enum.TryParse(Config.MobileResourceScannerModuleCurrentResource, out TechType moduleTechType))
            moduleTechType = TechType.None;

        SetCurrentResource(ScannerSource.Handheld, scannerTechType, preserveLingerWhenTurningOff: false);
        SetCurrentResource(ScannerSource.VehicleModule, moduleTechType, preserveLingerWhenTurningOff: false);
    }

    private static void SetCurrentResource(ScannerSource source, TechType techType, bool preserveLingerWhenTurningOff = true)
    {
        var techName = techType == TechType.None ? L.Get("InferiusQoL.MobileScanner.None") : Language.main.Get(techType);
        var wasTracking = GetCurrentTechType(source) != TechType.None;
        if (source == ScannerSource.VehicleModule)
        {
            _moduleTechType = techType;
            _moduleTechName = techName;
            ResetVehicleScannerHudCount();
        }
        else
        {
            _scannerTechType = techType;
            _scannerTechName = techName;
        }

        if (source == ScannerSource.VehicleModule) _moduleSelectionVersion++;
        else _scannerSelectionVersion++;

        var state = MobileScannerTrackerState.Current;
        if (state != null) state.CheckedFrame = -1;

        if (techType == TechType.None && wasTracking && preserveLingerWhenTurningOff)
        {
            if (state != null)
                state.VisibleUntil = Time.time + Mathf.Max(0, Config.MobileResourceScannerHighlightLingerSeconds);
        }
    }

    private static bool IsMenuHotkeyDown()
    {
        if (!MobileResourceScannerInput.GetButtonDown())
            return false;

        return IsConfiguredModifierHeld();
    }

    private static bool ShouldIgnoreMenuToggleForUiClick()
    {
        return IsLeftMouseMenuBinding()
            && EventSystem.current != null
            && EventSystem.current.IsPointerOverGameObject();
    }

    private static bool IsLeftMouseMenuBinding()
    {
#if BELOWZERO
        return Config.MobileResourceScannerMenuKey == KeyCode.Mouse0;
#else
        if (!InputCompatibility.IsInitialized || MobileResourceScannerInput.OpenMenu == GameInput.Button.None)
            return false;

        return IsLeftMouseBinding(GameInput.GetBinding(GameInput.Device.Keyboard, MobileResourceScannerInput.OpenMenu, GameInput.BindingSet.Primary))
            || IsLeftMouseBinding(GameInput.GetBinding(GameInput.Device.Keyboard, MobileResourceScannerInput.OpenMenu, GameInput.BindingSet.Secondary));
#endif
    }

    private static bool IsLeftMouseBinding(string binding)
    {
        return string.Equals(binding, "<Mouse>/leftButton", StringComparison.OrdinalIgnoreCase)
            || string.Equals(binding, "MouseButtonLeft", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsConfiguredModifierHeld()
    {
        return Config.MobileResourceScannerMenuModifier switch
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

    private static bool IsPlayerPilotingVehicle(Player player)
    {
        return player != null
            && (
#if SUBNAUTICA
                player.inSeamoth ||
#elif BELOWZERO
                player.inSeatruckPilotingChair ||
#endif
                player.inExosuit
                || player.GetVehicle() != null
                || player.currentMountedVehicle != null
                || player.motorMode == Player.MotorMode.Vehicle
                || player.motorMode == Player.MotorMode.Mech);
    }

    private static void UpdateScannerReticleHint(ScannerTool scanner)
    {
        if (!Enabled
            || MenuGameObject != null
            || HandReticle.main == null
            || scanner == null
            || !scanner.isDrawn
            || !MobileResourceScannerInput.IsAvailable
            || !MobileResourceScannerItem.IsEquipped())
        {
            return;
        }

        var formattedButton = FormatMenuBinding();
        if (string.IsNullOrEmpty(formattedButton))
            return;

        var selfScan = HandReticle.main.GetText("Self-scan", false, GameInput.Button.AltTool);
        var scanResource = Language.main.GetFormat("HandReticleAddButtonFormat", L.Get("InferiusQoL.MobileScanner.ScanResource"), formattedButton);
        HandReticle.main.SetTextRaw(HandReticle.TextType.Use, $"{selfScan}, {scanResource}");
    }

    private static string FormatMenuBinding()
    {
        var button = MobileResourceScannerInput.FormatBinding();
        var modifier = Config.MobileResourceScannerMenuModifier;
        if (string.IsNullOrEmpty(modifier) || modifier == "None")
            return button;

        return $"{GetModifierDisplayName(modifier)} + {button}";
    }

    private static string GetModifierDisplayName(string modifier)
    {
        return modifier switch
        {
            "LeftShift" => L.Get("InferiusQoL.Input.LeftShift"),
            "RightShift" => L.Get("InferiusQoL.Input.RightShift"),
            "LeftCtrl" => L.Get("InferiusQoL.Input.LeftCtrl"),
            "RightCtrl" => L.Get("InferiusQoL.Input.RightCtrl"),
            "LeftAlt" => L.Get("InferiusQoL.Input.LeftAlt"),
            "RightAlt" => L.Get("InferiusQoL.Input.RightAlt"),
            _ => modifier,
        };
    }

    private static bool TryGetHeldScanner(out ScannerTool scanner)
    {
        scanner = null!;
        var tool = Inventory.main?.GetHeldTool();
        if (tool == null)
            return false;

        scanner = tool as ScannerTool ?? tool.GetComponent<ScannerTool>();
        return scanner != null && scanner.isDrawn;
    }

    private static bool CanUseHeldScannerSource()
    {
        return MobileResourceScannerItem.IsEquipped()
            && TryGetHeldScanner(out var scanner)
            && scanner.energyMixin != null
            && scanner.energyMixin.charge > 0f;
    }

    private static bool TryConsumeScannerEnergy(ScannerSource source, MobileScannerTrackerState state, out bool powerDrawn)
    {
        powerDrawn = false;
        if (source == ScannerSource.VehicleModule && TryGetPilotedVehicleWithModule(out var vehicle) && vehicle != null)
            return TryConsumeVehicleEnergy(vehicle, state, out powerDrawn);

        if (!TryGetHeldScanner(out var scanner) || scanner.energyMixin == null)
            return false;

        var amount = GetScanEnergyAmount(
            scanner.powerConsumption*0.5f,
            Config.MobileResourceScannerEnergyUsePercent,
            Config.MobileResourceScannerIntervalSeconds);
        if (amount <= 0f || scanner.energyMixin.ConsumeEnergy(amount))
        {
            powerDrawn = amount > 0f;
            return true;
        }

        if (Time.time >= state.NextPowerWarningTime)
        {
            ErrorMessage.AddWarning(L.Get("InferiusQoL.MobileScanner.ScannerBatteryDepleted"));
            state.NextPowerWarningTime = Time.time + 5f;
        }

        return false;
    }

    private static bool TryConsumeVehicleEnergy(ScannerVehicleContext vehicle, MobileScannerTrackerState state, out bool powerDrawn)
    {
        powerDrawn = false;
        var amount = GetScanEnergyAmount(
            ScannerBasePowerConsumptionPerSecond,
            Config.MobileResourceScannerModuleEnergyUsePercent,
            Config.MobileResourceScannerModuleIntervalSeconds);
        if (amount <= 0f || vehicle.ConsumeEnergy(amount))
        {
            powerDrawn = amount > 0f;
            return true;
        }

        if (Time.time >= state.NextPowerWarningTime)
        {
            ErrorMessage.AddWarning(L.Get("InferiusQoL.MobileScanner.VehicleBatteryDepleted"));
            state.NextPowerWarningTime = Time.time + 5f;
        }

        return false;
    }

    private static float GetScanEnergyAmount(float powerConsumptionPerSecond, int energyUsePercent, int intervalSeconds)
    {
        var energyMultiplier = Mathf.Clamp(energyUsePercent, 0, 200) / 100f;
        return Mathf.Max(0f, powerConsumptionPerSecond * Mathf.Max(1, intervalSeconds) * energyMultiplier);
    }

    private static void ResetVehicleScannerHudCount()
    {
        if (MobileScannerTrackerState.Current is { } state) state.VehicleTargetCount = -1;
        _displayedVehicleTargetCount = int.MinValue;
        if (VehicleScannerHudGameObject != null)
        {
            VehicleScannerHudGameObject.SetActive(false);
        }
    }

    private static void UpdateVehicleScannerHud()
    {
        if (!ShouldShowVehicleScannerHud())
        {
            if (VehicleScannerHudGameObject != null)
            {
                VehicleScannerHudGameObject.SetActive(false);
            }

            return;
        }

        EnsureVehicleScannerHud();
        if (VehicleScannerHudGameObject == null || VehicleScannerHudCountText == null)
        {
            return;
        }

        UpdateVehicleScannerHudPosition();
        var count = MobileScannerTrackerState.Current?.VehicleTargetCount ?? -1;
        if (_displayedVehicleTargetCount != count)
        {
            VehicleScannerHudCountText.text = count >= 0 ? count.ToString() : string.Empty;
            _displayedVehicleTargetCount = count;
        }
        if (!VehicleScannerHudGameObject.activeSelf) VehicleScannerHudGameObject.SetActive(true);
    }

    private static bool ShouldShowVehicleScannerHud()
    {
        if (!Enabled
            || _moduleTechType == TechType.None
            || !TryGetPilotedVehicleWithModule(out var vehicle)
            || vehicle == null
            || !vehicle.HasEnoughEnergy(MinimumVehicleEnergy))
        {
            return false;
        }

        return true;
    }

    private static void EnsureVehicleScannerHud()
    {
        if (VehicleScannerHudGameObject != null || uGUI.main?.hud == null)
        {
            return;
        }

        VehicleScannerHudGameObject = new GameObject("InferiusMobileResourceScannerVehicleHud");
        _displayedVehicleTargetCount = int.MinValue;
        VehicleScannerHudGameObject.transform.SetParent(uGUI.main.hud.transform, false);

        var rootRect = VehicleScannerHudGameObject.AddComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(1f, 0f);
        rootRect.anchorMax = new Vector2(1f, 0f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.localScale = Vector3.one;
        rootRect.anchoredPosition = GetVehicleScannerHudPosition();
        rootRect.sizeDelta = new Vector2(VehicleHudSize, VehicleHudSize);

        var outerRing = CreateCircularHudImage(
            VehicleScannerHudGameObject.transform,
            "OuterRing",
            new Vector2(VehicleHudSize, VehicleHudSize),
            Vector2.zero,
            GetVehicleHudOuterRingSprite(),
            VehicleHudOuterRingColor);
        outerRing.raycastTarget = false;

        var ring = CreateCircularHudImage(
            VehicleScannerHudGameObject.transform,
            "ScannerRing",
            new Vector2(48, 48),
            Vector2.zero,
            GetVehicleHudRingSprite(),
            VehicleHudRingColor);
        ring.raycastTarget = false;

        VehicleScannerHudCountText = CreateText(
            VehicleScannerHudGameObject.transform,
            "TargetCount",
            "0",
            18f,
            FontStyles.Bold,
            TextAlignmentOptions.Center,
            VehicleHudTextColor,
            new Vector2(50, 32),
            Vector2.zero);
        VehicleScannerHudCountText.raycastTarget = false;

        VehicleScannerHudGameObject.SetActive(false);
    }

    private static void UpdateVehicleScannerHudPosition()
    {
        if (VehicleScannerHudGameObject?.transform is RectTransform rect)
        {
            rect.anchoredPosition = GetVehicleScannerHudPosition();
        }
    }

    private static Vector2 GetVehicleScannerHudPosition()
    {
        return new Vector2(
            Mathf.Clamp(Config.MobileResourceScannerModuleHudPipX, -800, 0),
            Mathf.Clamp(Config.MobileResourceScannerModuleHudPipY, 0, 700));
    }

    private static Image CreateCircularHudImage(Transform parent, string name, Vector2 size, Vector2 position, Sprite sprite, Color color)
    {
        var gameObject = new GameObject(name);
        gameObject.transform.SetParent(parent, false);
        SetupRect(gameObject.AddComponent<RectTransform>(), size, position);
        var image = gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        return image;
    }

    private static Sprite GetVehicleHudOuterRingSprite()
    {
        return VehicleHudOuterRingSprite ??= IconLoader.Load("MobileScannerHudHighlight.png") ?? CreateRingSprite(64, 27.5f, 31f);
    }

    private static Sprite GetVehicleHudRingSprite()
    {
        return VehicleHudRingSprite ??= CreateRingSprite(64, 24f, 32f);
    }

    private static Sprite CreateRingSprite(int size, float innerRadius, float outerRadius)
    {
        var texture = new Texture2D(size, size, TextureFormat.ARGB32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        var center = (size - 1) * 0.5f;
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                var alpha = Mathf.Clamp01(outerRadius + 0.75f - distance) * Mathf.Clamp01(distance - innerRadius + 0.75f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static void PlayVehicleModuleScanPulse()
    {
        var hasVehicle = TryGetPilotedVehicleWithModule(out var vehicle);
        if (!Config.MobileResourceScannerModuleAudioPulse
            || !hasVehicle
            || vehicle == null)
        {
            return;
        }

        ScannerModuleAudio.Play(vehicle.GameObject, ModulePulseVolume);
    }

    private static int GetRangeMeters(ScannerSource source)
    {
        return source == ScannerSource.VehicleModule
            ? Config.MobileResourceScannerModuleRangeMeters
            : Config.MobileResourceScannerRangeMeters;
    }

    private static int GetIntervalSeconds(ScannerSource source)
    {
        return source == ScannerSource.VehicleModule
            ? Config.MobileResourceScannerModuleIntervalSeconds
            : Config.MobileResourceScannerIntervalSeconds;
    }

    private static TechType GetMenuSourceIcon(ScannerSource source)
    {
        if (source != ScannerSource.VehicleModule || !TryGetPilotedVehicleWithModule(out var vehicle))
        {
            return TechType.Scanner;
        }

        return vehicle!.IconTechType;
    }

    private static TechType GetCurrentTechType(ScannerSource source)
    {
        return source == ScannerSource.VehicleModule ? _moduleTechType : _scannerTechType;
    }

    private static string GetCurrentTechName(ScannerSource source)
    {
        return source == ScannerSource.VehicleModule ? _moduleTechName : _scannerTechName;
    }

    private static bool TryGetPilotedVehicleWithModule(out ScannerVehicleContext? vehicle)
    {
        vehicle = null;
        // Unity can retain a managed wrapper after destroying the native player.
        // ?. only checks the managed reference and still calls into that wrapper.
        var player = Player.main;
        if (player == null)
            return false;

        var mountedVehicle = player.GetVehicle();
        if (IsVehicleModuleEquipped(mountedVehicle))
        {
            if (_cachedVehicleContext?.Vehicle != mountedVehicle)
                _cachedVehicleContext = new ScannerVehicleContext(mountedVehicle!);
            vehicle = _cachedVehicleContext;
            return true;
        }

#if BELOWZERO
        var segment = player.GetComponentInParent<SeaTruckSegment>();
        if (segment != null)
        {
            var seatruck = segment.motor;
            if (seatruck != null && seatruck.upgrades != null && seatruck.upgrades.modules != null
                && MobileResourceScannerVehicleModule.TechType != TechType.None
                && seatruck.upgrades.modules.GetCount(MobileResourceScannerVehicleModule.TechType) > 0)
            {
                if (_cachedVehicleContext?.Seatruck != seatruck)
                    _cachedVehicleContext = new ScannerVehicleContext(seatruck);
                vehicle = _cachedVehicleContext;
                return true;
            }
        }
#endif

        return false;
    }

    private static bool IsVehicleModuleEquipped(Vehicle? vehicle)
    {
        return vehicle != null
            && vehicle.modules != null
            && MobileResourceScannerVehicleModule.TechType != TechType.None
            && vehicle.modules.GetCount(MobileResourceScannerVehicleModule.TechType) > 0;
    }

    private static List<TechType> GetAvailableTechTypes(ScannerSource source)
    {
        var techs = new List<TechType>();
        if (Config.MobileResourceScannerShowAllTechTypes)
        {
            foreach (TechType techType in Enum.GetValues(typeof(TechType)))
            {
                if (IsAllowedTechType(techType))
                    techs.Add(techType);
            }
        }
        else
        {
            TryGetMenuScanOrigin(source, out var origin);
            var range = GetRangeMeters(source);
            var currentTechType = GetCurrentTechType(source);
            NearbyTechTypeBuffer.Clear();
            ResourceTrackerDatabase.GetTechTypesInRange(origin, range, NearbyTechTypeBuffer);
            foreach (var techType in NearbyTechTypeBuffer)
            {
                if (IsAllowedTechType(techType))
                    techs.Add(techType);
            }
            NearbyTechTypeBuffer.Clear();

            if (currentTechType != TechType.None && IsAllowedTechType(currentTechType) && !techs.Contains(currentTechType))
                techs.Add(currentTechType);
        }

        techs.Sort((a, b) => string.Compare(Language.main.Get(a), Language.main.Get(b), StringComparison.Ordinal));
        return techs;
    }

    private static bool TryGetMenuScanOrigin(ScannerSource source, out Vector3 origin)
    {
        if (MainCamera.camera != null)
        {
            origin = MainCamera.camera.transform.position;
            return true;
        }

        if (source == ScannerSource.VehicleModule && TryGetPilotedVehicleWithModule(out var vehicle) && vehicle != null)
        {
            origin = vehicle.Position;
            return true;
        }

        if (Player.main != null)
        {
            origin = Player.main.transform.position;
            return true;
        }

        origin = Vector3.zero;
        return false;
    }

    private static bool IsAllowedTechType(TechType techType)
    {
        return techType != TechType.None && PassesPdaScanRequirement(techType);
    }

    private static bool PassesPdaScanRequirement(TechType techType)
    {
        if (!Config.MobileResourceScannerRequireScanned)
        {
            return true;
        }

        // Some tracker targets, like drillable deposits, do not have PDA scanner
        // entries and would otherwise be hidden forever by the completed-entry check.
        return !PDAScanner.HasEntry(techType) || PDAScanner.ContainsCompleteEntry(techType);
    }

    private static void FilterMenuEntries(GameObject gridGameObject, string value)
    {
        var lower = (value ?? string.Empty).ToLowerInvariant();
        var count = 0;
        foreach (var tile in gridGameObject.GetComponentsInChildren<MobileResourceScannerTile>(true))
        {
            var active = value == null || value.Length < 2 || tile.MatchesFilter(lower);
            tile.gameObject.SetActive(active);
            if (active)
                count++;
        }

        var rect = gridGameObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, CalculateGridHeight(count));

        var grid = gridGameObject.GetComponent<MobileResourceScannerGrid>();
        if (grid != null)
            grid.RefreshVisibleItems();
    }

    private static void SetupButton(GameObject gameObject, TechType techType, ScannerSource source)
    {
        gameObject.name = $"Button{techType}";
        var button = gameObject.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(() =>
        {
            SetCurrentResource(source, techType);
            if (source == ScannerSource.VehicleModule)
                Config.MobileResourceScannerModuleCurrentResource = techType.ToString();
            else
                Config.MobileResourceScannerCurrentResource = techType.ToString();

            Config.Save();
            ErrorMessage.AddWarning(L.Get("InferiusQoL.MobileScanner.ResourceSet", GetCurrentTechName(source)));
            CloseMenu();
        });

        var tile = gameObject.GetComponent<MobileResourceScannerTile>();
        if (tile != null)
            tile.SetCurrent(techType == GetCurrentTechType(source));
    }

    private static GameObject CreateResourceTile(Transform parent, MobileResourceScannerGrid grid, TechType techType, ScannerSource source)
    {
        var tileObject = new GameObject($"Tile{techType}");
        tileObject.transform.SetParent(parent, false);

        var rect = tileObject.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(TileWidth, TileHeight);

        var background = tileObject.AddComponent<Image>();
        background.color = MobileResourceScannerTile.NormalColor;

        var button = tileObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.transition = Selectable.Transition.ColorTint;
        var colors = ColorBlock.defaultColorBlock;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
        colors.selectedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
        colors.pressedColor = new Color(0.78f, 0.94f, 1f, 1f);
        colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 0.45f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        var accent = CreatePanel(tileObject.transform, "CurrentAccent", new Vector2(5, TileHeight - 16), new Vector2(-TileWidth / 2f + 8f, 0), new Color(1f, 0.76f, 0.26f, 0.95f)).GetComponent<Image>();
        accent.gameObject.SetActive(false);

        var icon = CreateIcon(tileObject.transform, "Icon", techType, new Vector2(42, 42), new Vector2(0, 18), Color.white);
        if (techType == TechType.None)
        {
            icon.gameObject.SetActive(false);
            CreateText(tileObject.transform, "OffGlyph", L.Get("InferiusQoL.MobileScanner.Off"), 18f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, 0.82f, 0.42f, 0.96f), new Vector2(64, 32), new Vector2(0, 18));
        }

        var label = CreateText(
            tileObject.transform,
            "Label",
            techType == TechType.None ? L.Get("InferiusQoL.MobileScanner.None") : Language.main.Get(techType),
            13f,
            FontStyles.Bold,
            TextAlignmentOptions.Center,
            BrightTextColor,
            new Vector2(TileWidth - 18, 34),
            new Vector2(0, -29));
        label.enableAutoSizing = true;
        label.fontSizeMin = 9f;
        label.fontSizeMax = 13f;
        label.overflowMode = TextOverflowModes.Ellipsis;

        var tile = tileObject.AddComponent<MobileResourceScannerTile>();
        tile.Initialize(techType, button, background, accent, icon, label);
        grid.Register(tile);

        return tileObject;
    }

    private static GameObject CreateFilterInput(Transform parent, Vector2 size, Vector2 position)
    {
        var input = UnityEngine.Object.Instantiate(uGUI.main.userInput.inputField.gameObject, parent);
        input.name = "FilterInput";
        var inputRect = input.GetComponent<RectTransform>();
        SetupRect(inputRect, size, position);

        foreach (var image in input.GetComponentsInChildren<Image>(true))
            image.color = new Color(0.02f, 0.12f, 0.16f, 0.86f);

        foreach (var text in input.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            text.color = BrightTextColor;
            text.fontSize = 15f;
            text.alignment = TextAlignmentOptions.MidlineLeft;
        }

        var textInput = input.GetComponentInChildren<TMP_InputField>();
        if (textInput != null && textInput.placeholder is TextMeshProUGUI placeholder)
        {
            placeholder.text = L.Get("InferiusQoL.MobileScanner.Filter");
            placeholder.color = new Color(0.68f, 0.86f, 0.88f, 0.55f);
        }

        return input;
    }

    private static GameObject CreatePanel(Transform parent, string name, Vector2 size, Vector2 position, Color color)
    {
        var gameObject = new GameObject(name);
        gameObject.transform.SetParent(parent, false);
        SetupRect(gameObject.AddComponent<RectTransform>(), size, position);
        var image = gameObject.AddComponent<Image>();
        image.color = color;
        return gameObject;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, string value, float size, FontStyles style, TextAlignmentOptions alignment, Color color, Vector2 rectSize, Vector2 position)
    {
        var gameObject = new GameObject(name);
        gameObject.transform.SetParent(parent, false);
        SetupRect(gameObject.AddComponent<RectTransform>(), rectSize, position);

        var text = gameObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    private static uGUI_Icon CreateIcon(Transform parent, string name, TechType techType, Vector2 size, Vector2 position, Color color)
    {
        var gameObject = new GameObject(name);
        gameObject.transform.SetParent(parent, false);
        SetupRect(gameObject.AddComponent<RectTransform>(), size, position);

        var icon = gameObject.AddComponent<uGUI_Icon>();
        icon.color = color;
        icon.raycastTarget = false;

        if (techType != TechType.None)
        {
            icon.sprite = SpriteManager.Get(techType, null);
            icon.enabled = icon.sprite != null;
            ScannerRoom.DrillableScanFeature.ApplyScannerIcon(icon, techType);
        }
        else
        {
            icon.enabled = false;
        }

        return icon;
    }

    private static void SetupRect(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.localScale = Vector3.one;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static int CalculateGridHeight(int itemCount)
    {
        if (itemCount <= 0)
            return TileHeight;

        var rows = Mathf.CeilToInt(itemCount / (float)TileColumns);
        return rows * TileHeight + Mathf.Max(0, rows - 1) * TileSpacing + 36;
    }

#if SUBNAUTICA
    [HarmonyPatch(typeof(uGUI_ResourceTracker), "IsVisibleNow")]
    private static class ResourceTrackerIsVisibleNowPatch
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            var target = AccessTools.Method(typeof(Equipment), nameof(Equipment.GetCount));
            var replacement = AccessTools.Method(typeof(MobileResourceScannerFeature), nameof(GetScannerCountFallback));

            for (var i = 0; i < codes.Count; i++)
            {
                if (codes[i].opcode == OpCodes.Callvirt
                    && codes[i].operand is MethodInfo method
                    && method == target)
                {
                    codes.Insert(i + 1, new CodeInstruction(OpCodes.Ldarg_0));
                    codes.Insert(i + 2, new CodeInstruction(OpCodes.Call, replacement));
                    break;
                }
            }

            return codes.AsEnumerable();
        }
    }
#endif

    internal static void OnTrackerDestroyed(uGUI_ResourceTracker tracker)
    {
        try
        {
            if (MobileScannerTrackerState.IsCurrent(tracker))
            {
                _cachedVehicleContext = null;
                ResetVehicleScannerHudCount();
                CloseMenu();
            }
        }
        finally
        {
            // Scene teardown can destroy the menu/HUD before the tracker.
            MobileScannerTrackerState.Remove(tracker);
        }
    }

    [HarmonyPatch(typeof(IngameMenu), nameof(IngameMenu.Open))]
    private static class IngameMenuOpenPatch
    {
        public static bool Prefix()
        {
            if (MenuGameObject == null)
                return true;

            CloseMenu();
            GameInput.ClearInput();
            return false;
        }
    }

    [HarmonyPatch(typeof(QuickSlots), nameof(QuickSlots.SlotNext))]
    private static class QuickSlotsSlotNextPatch
    {
        public static bool Prefix()
        {
            return !IsMenuOpen;
        }
    }

    [HarmonyPatch(typeof(QuickSlots), nameof(QuickSlots.SlotPrevious))]
    private static class QuickSlotsSlotPreviousPatch
    {
        public static bool Prefix()
        {
            return !IsMenuOpen;
        }
    }

    [HarmonyPatch(typeof(Vehicle), nameof(Vehicle.SlotNext))]
    private static class VehicleSlotNextPatch
    {
        public static bool Prefix()
        {
            return !IsMenuOpen;
        }
    }

    [HarmonyPatch(typeof(Vehicle), nameof(Vehicle.SlotPrevious))]
    private static class VehicleSlotPreviousPatch
    {
        public static bool Prefix()
        {
            return !IsMenuOpen;
        }
    }

    [HarmonyPatch(typeof(Exosuit), nameof(Exosuit.SlotNext))]
    private static class ExosuitSlotNextPatch
    {
        public static bool Prefix()
        {
            return !IsMenuOpen;
        }
    }

    [HarmonyPatch(typeof(Exosuit), nameof(Exosuit.SlotPrevious))]
    private static class ExosuitSlotPreviousPatch
    {
        public static bool Prefix()
        {
            return !IsMenuOpen;
        }
    }

    [HarmonyPatch(typeof(ScannerTool), nameof(ScannerTool.Update))]
    private static class ScannerToolUpdatePatch
    {
        public static void Postfix(ScannerTool __instance)
        {
            UpdateScannerReticleHint(__instance);
        }
    }

    [HarmonyPatch(typeof(Vehicle), nameof(Vehicle.OnUpgradeModuleUse))]
    private static class VehicleOnUpgradeModuleUsePatch
    {
        public static bool Prefix(Vehicle __instance, TechType techType)
        {
            return !TryHandleVehicleModuleUse(new ScannerVehicleContext(__instance), techType);
        }
    }

#if SUBNAUTICA
    [HarmonyPatch(typeof(SeaMoth), nameof(SeaMoth.OnUpgradeModuleUse))]
    private static class SeaMothOnUpgradeModuleUsePatch
    {
        public static bool Prefix(SeaMoth __instance, TechType techType)
        {
            return !TryHandleVehicleModuleUse(new ScannerVehicleContext(__instance), techType);
        }
    }
#endif

#if BELOWZERO
    [HarmonyPatch(typeof(SeaTruckUpgrades), "OnUpgradeModuleUse")]
    private static class SeaTruckUpgradesOnUpgradeModuleUsePatch
    {
        public static bool Prefix(SeaTruckUpgrades __instance, TechType techType)
        {
            if (__instance?.motor == null)
                return true;
            return !TryHandleVehicleModuleUse(new ScannerVehicleContext(__instance.motor), techType);
        }
    }
#endif

    private static bool TryHandleVehicleModuleUse(ScannerVehicleContext vehicle, TechType techType)
    {
        if (!Enabled || !MobileResourceScannerVehicleModule.IsScannerModule(techType))
            return false;

        if (MenuGameObject != null)
        {
            CloseMenu();
            GameInput.ClearInput();
            return true;
        }

        ShowMenuFromVehicle(vehicle);
        return true;
    }
}
