namespace InferiusQoL.Features.TeleportBeacon;

using InferiusQoL.Localization;
using InferiusQoL.Config;
using InferiusQoL.Logging;
using UnityEngine;

/// <summary>
/// IMGUI overlay for Teleport Beacon. Shown when clicking a beacon:
/// - Text input for naming the beacon
/// - List of all other beacons with name, distance, and cost
/// - Teleport / Close buttons
///
/// Uses Unity's OnGUI callback: quick, but visually simple.
/// </summary>
public class TeleportBeaconUI : MonoBehaviour
{
    private TeleportBeaconBehavior? _beacon;
    private bool _open = false;
    private Rect _windowRect = new Rect(200, 100, 500, 500);
    private Vector2 _scrollPosition = Vector2.zero;
    private string _nameEdit = "";
    private string _statusMessage = "";

    private void Awake()
    {
        _beacon = GetComponent<TeleportBeaconBehavior>();
    }

    public void Show()
    {
        if (_beacon == null) return;
        _open = true;
        _nameEdit = _beacon.Data.name;
        _statusMessage = "";
        _scrollPosition = Vector2.zero;

        UWE.Utils.lockCursor = false;
    }

    public void Hide()
    {
        _open = false;
        UWE.Utils.lockCursor = true;
    }

    private void OnGUI()
    {
        if (!_open || _beacon == null) return;

        GUI.skin.label.fontSize = 14;
        GUI.skin.button.fontSize = 13;
        GUI.skin.textField.fontSize = 14;

        _windowRect = GUILayout.Window(10_345_210, _windowRect, DrawWindow, L.Get("InferiusTeleportBeacon"));
    }

    private void DrawWindow(int windowID)
    {
        if (_beacon == null) return;

        GUILayout.Label(L.Get("InferiusQoL.Teleport.BeaconName"));
        GUILayout.BeginHorizontal();
        _nameEdit = GUILayout.TextField(_nameEdit ?? "", GUILayout.Width(350));
        if (GUILayout.Button(L.Get("InferiusQoL.Teleport.Save"), GUILayout.Width(80)))
        {
            var data = _beacon.Data;
            data.name = string.IsNullOrWhiteSpace(_nameEdit) ? L.Get("InferiusQoL.Teleport.DefaultName") : _nameEdit.Trim();
            TeleportBeaconSaveManager.Update(data);
            _statusMessage = L.Get("InferiusQoL.Teleport.NameSaved");
            QoLLog.Info(Category.Teleport, $"Renamed beacon {_beacon.Id} to '{data.name}'");
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(10);
        GUILayout.Label(L.Get("InferiusQoL.Teleport.ChipSlot", ChipSlotText()));
        GUILayout.BeginHorizontal();
        if (_beacon.Data.efficiencyTier > 0)
        {
            if (GUILayout.Button(L.Get("InferiusQoL.Teleport.RemoveChip"), GUILayout.Width(120)))
                RemoveChip();
        }
        else
        {
            if (GUILayout.Button(L.Get("InferiusQoL.Teleport.InstallChip"), GUILayout.Width(160)))
                InstallBestChip();
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(10);
        GUILayout.Label(L.Get("InferiusQoL.Teleport.Destinations"));

        _scrollPosition = GUILayout.BeginScrollView(_scrollPosition, GUILayout.Height(280));

        var otherBeacons = TeleportBeaconBehavior.GetDestinations(_beacon);
        foreach (var b in otherBeacons)
        {
            GUILayout.BeginHorizontal(GUI.skin.box);
            GUILayout.Label(_beacon.GetDestinationLabel(b), GUILayout.Width(330));
            if (GUILayout.Button(L.Get("InferiusQoL.Teleport.Teleport"), GUILayout.Width(100), GUILayout.Height(40)))
            {
                if (_beacon.TryTeleportTo(b, out string reason))
                {
                    Hide();
                }
                else
                {
                    _statusMessage = L.Get("InferiusQoL.Teleport.Failed", reason);
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(5);
        }

        if (otherBeacons.Count == 0)
        {
            GUILayout.Label(L.Get("InferiusQoL.Teleport.NoDestinations"));
        }

        GUILayout.EndScrollView();

        GUILayout.Space(10);

        if (!string.IsNullOrEmpty(_statusMessage))
            GUILayout.Label(_statusMessage);

        if (GUILayout.Button(L.Get("InferiusQoL.Teleport.Close"), GUILayout.Height(30)))
        {
            Hide();
        }

        GUI.DragWindow();
    }

    private void OnDisable()
    {
        if (_open) Hide();
    }

    private string ChipSlotText()
    {
        if (_beacon == null) return "-";
        return _beacon.Data.efficiencyTier switch
        {
            1 => L.Get("InferiusQoL.Teleport.ChipCost", 1, InferiusConfig.Instance.TeleportEfficiencyMK1Percent),
            2 => L.Get("InferiusQoL.Teleport.ChipCost", 2, InferiusConfig.Instance.TeleportEfficiencyMK2Percent),
            3 => L.Get("InferiusQoL.Teleport.ChipCost", 3, InferiusConfig.Instance.TeleportEfficiencyMK3Percent),
            _ => L.Get("InferiusQoL.Teleport.Empty"),
        };
    }

    private void InstallBestChip()
    {
        if (_beacon == null) return;
        var inv = Inventory.main;
        if (inv?.container == null) return;

        var (tier, tt) = TeleportEfficiencyChips.FindHighestInInventory();
        if (tier == 0 || tt == TechType.None)
        {
            _statusMessage = L.Get("InferiusQoL.Teleport.NoChipInInventory");
            return;
        }

        // Find the Pickupable instance and remove it from inventory.
        var items = new System.Collections.Generic.List<InventoryItem>();
        foreach (var it in inv.container)
        {
            if (it?.item == null) continue;
            if (it.item.GetTechType() == tt)
            {
                items.Add(it);
                break;
            }
        }
        if (items.Count == 0)
        {
            _statusMessage = L.Get("InferiusQoL.Teleport.ChipNotFound");
            return;
        }

        inv.container.RemoveItem(items[0].item, forced: true);
        UnityEngine.Object.Destroy(items[0].item.gameObject);

        var data = _beacon.Data;
        data.efficiencyTier = tier;
        TeleportBeaconSaveManager.Update(data);

        _statusMessage = L.Get("InferiusQoL.Teleport.ChipInstalled", tier);
        InferiusQoL.Logging.QoLLog.Info(
            InferiusQoL.Logging.Category.Teleport,
            $"Beacon '{_beacon.Data.name}' installed efficiency chip MK{tier}");
    }

    private void RemoveChip()
    {
        if (_beacon == null) return;

        var tier = _beacon.Data.efficiencyTier;
        if (tier == 0)
        {
            _statusMessage = L.Get("InferiusQoL.Teleport.NoChipInstalled");
            return;
        }

        if (!TeleportEfficiencyChips.TryGiveChipToPlayer(tier))
        {
            _statusMessage = L.Get("InferiusQoL.Teleport.InventoryFull");
            return;
        }

        var data = _beacon.Data;
        data.efficiencyTier = 0;
        TeleportBeaconSaveManager.Update(data);

        _statusMessage = L.Get("InferiusQoL.Teleport.ChipRemoved", tier);
    }
}
