namespace InferiusQoL.Features.TeleportBeacon;

using InferiusQoL.Localization;
using System.Collections.Generic;
using System.Linq;
using InferiusQoL.Config;
using InferiusQoL.Logging;
using UnityEngine;

/// <summary>
/// MonoBehaviour on each spawned Teleport Beacon. It owns destination discovery,
/// route quoting, power validation, and final player placement.
/// </summary>
public class TeleportBeaconBehavior : MonoBehaviour, IHandTarget
{
    public static readonly List<TeleportBeaconBehavior> All = new List<TeleportBeaconBehavior>();
    private const float EnergyEpsilon = 0.001f;

    public float cooldownUntil = 0f;

    private TeleportBeaconUI? _ui;

    public string Id => GetComponent<UniqueIdentifier>()?.Id ?? "";

    public TeleportBeaconSaveManager.BeaconData Data =>
        TeleportBeaconSaveManager.GetOrCreate(Id);

    public bool IsConstructed
    {
        get
        {
            var constructable = GetComponent<Constructable>();
            return constructable == null || constructable.constructed;
        }
    }

    public bool IsUsable => isActiveAndEnabled && IsConstructed;

    private void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
        if (_ui == null) _ui = gameObject.AddComponent<TeleportBeaconUI>();
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    public void OnHandHover(GUIHand hand)
    {
        if (!InferiusConfig.Instance.TeleportBeaconEnabled || !IsConstructed) return;

        HandReticle.main.SetIcon(HandReticle.IconType.Interact);
        HandReticle.main.SetText(HandReticle.TextType.Hand, GetHoverText(), false);
    }

    public void OnHandClick(GUIHand hand)
    {
        if (!InferiusConfig.Instance.TeleportBeaconEnabled || !IsConstructed) return;
        _ui?.Show();
    }

    public string GetHoverText()
    {
        var name = Data.name;
        return GetDestinations(this).Count > 0 ? L.Get("InferiusQoL.Teleport.Open", name) : L.Get("InferiusQoL.Teleport.NoOtherBeacons", name);
    }

    public bool IsOnCooldown(out int secondsRemaining)
    {
        if (Time.time < cooldownUntil)
        {
            secondsRemaining = Mathf.CeilToInt(cooldownUntil - Time.time);
            return true;
        }
        secondsRemaining = 0;
        return false;
    }

    public bool TryTeleportTo(TeleportBeaconBehavior target, out string failReason)
    {
        failReason = "";

        if (target == null || target == this || !target.IsUsable)
        {
            failReason = L.Get("InferiusQoL.Teleport.InvalidDestination");
            return false;
        }

        if (!TryCreateQuote(target, out var quote, out failReason))
            return false;

        if (!quote.Free && !ConsumePlannedEnergy(quote, out failReason))
            return false;

        var targetT = target.transform;
        var destination = targetT.position + targetT.forward * 2f + Vector3.up * 1f;
        var rotation = Quaternion.LookRotation(-targetT.forward);

        var player = Player.main;
        if (player != null)
        {
            player.SetPosition(destination, rotation);

            var targetSub = FindSubAt(destination) ?? target.GetComponentInParent<SubRoot>();
#if BELOWZERO
            player.SetCurrentSub(targetSub);
#else
            player.SetCurrentSub(targetSub, true);
#endif
            player.OnPlayerPositionCheat();

            if (player.rigidBody != null)
            {
                player.rigidBody.velocity = Vector3.zero;
                player.rigidBody.ResetInertiaTensor();
            }
        }

        var cfg = InferiusConfig.Instance;
        cooldownUntil = Time.time + cfg.TeleportCooldownSeconds;
        target.cooldownUntil = Time.time + cfg.TeleportCooldownSeconds;

        QoLLog.Info(Category.Teleport,
            $"Teleport '{Data.name}' -> '{target.Data.name}' ({quote.Distance:0}m, {quote.TotalCost:0} J total)");
        return true;
    }

    public float EstimateCost(TeleportBeaconBehavior target)
    {
        return TryCreateQuote(target, out var quote, out _) ? quote.TotalCost : 0f;
    }

    public bool TryCreateQuote(TeleportBeaconBehavior target, out TeleportQuote quote, out string failReason)
    {
        quote = default;
        failReason = "";
        var cfg = InferiusConfig.Instance;

        if (IsOnCooldown(out int cd))
        {
            failReason = L.Get("InferiusQoL.Teleport.Cooldown", cd);
            return false;
        }

        if (target.IsOnCooldown(out int targetCd))
        {
            failReason = L.Get("InferiusQoL.Teleport.TargetCooldown", targetCd);
            return false;
        }

        var freeMode = cfg.TeleportAlwaysFree || !GameModeCompatibility.RequiresPower();
        var sourceRelay = GetComponentInParent<PowerRelay>();
        var targetRelay = target.GetComponentInParent<PowerRelay>();
        var distance = Vector3.Distance(transform.position, target.transform.position);
        var distanceCost = (distance / 100f) * cfg.TeleportCostPerHundredMeters;
        var sourceCost = cfg.TeleportSourceCostJoules + (distanceCost * 0.5f);
        var targetCost = cfg.TeleportTargetCostJoules + (distanceCost * 0.5f);

        sourceCost *= cfg.GetEfficiencyMultiplier(Data.efficiencyTier);
        targetCost *= cfg.GetEfficiencyMultiplier(target.Data.efficiencyTier);

        if (freeMode)
        {
            quote = new TeleportQuote(distance, 0f, 0f, null, null, true);
            return true;
        }

        if (!HasMinimumPower(sourceRelay, cfg.TeleportMinBasePowerPercent))
        {
            failReason = L.Get("InferiusQoL.Teleport.SourcePowerLow");
            return false;
        }

        if (!HasMinimumPower(targetRelay, cfg.TeleportMinBasePowerPercent))
        {
            failReason = L.Get("InferiusQoL.Teleport.TargetPowerLow");
            return false;
        }

        quote = new TeleportQuote(distance, sourceCost, targetCost, sourceRelay, targetRelay, false);
        if (!HasPlannedEnergy(quote, out var missingEnergy))
        {
            failReason = L.Get("InferiusQoL.Teleport.EnergyNeeded", missingEnergy);
            return false;
        }

        return true;
    }

    public string GetDestinationLabel(TeleportBeaconBehavior target)
    {
        var distanceText = GetDistanceDirectionText(transform.position, target.transform.position);
        var cost = EstimateCost(target);
        return $"{target.Data.name}\n{distanceText}, {cost:0} J";
    }

    public static List<TeleportBeaconBehavior> GetDestinations(TeleportBeaconBehavior source)
    {
        return All
            .Where(b => b != null && b != source && b.IsUsable)
            .OrderBy(b => (source.transform.position - b.transform.position).sqrMagnitude)
            .ToList();
    }

    private static SubRoot? FindSubAt(Vector3 position)
    {
        var colliders = Physics.OverlapSphere(position, 2f);
        foreach (var c in colliders)
        {
            if (c == null) continue;
            var sub = c.GetComponentInParent<SubRoot>();
            if (sub != null) return sub;
        }
        return null;
    }

    public static bool HasMinimumPower(PowerRelay? relay, float minPercent)
    {
        if (relay == null) return false;
        if (relay.GetMaxPower() <= 0f) return false;
        var ratio = relay.GetPower() / relay.GetMaxPower() * 100f;
        return ratio >= minPercent;
    }

    private static bool HasPlannedEnergy(TeleportQuote quote, out float missingEnergy)
    {
        missingEnergy = 0f;
        var reservations = new Dictionary<PowerRelay, float>();
        Reserve(quote.SourceRelay, quote.SourceCost, reservations, ref missingEnergy);
        Reserve(quote.TargetRelay, quote.TargetCost, reservations, ref missingEnergy);
        return missingEnergy <= EnergyEpsilon;
    }

    private static void Reserve(PowerRelay? relay, float amount, Dictionary<PowerRelay, float> reservations, ref float missingEnergy)
    {
        if (amount <= EnergyEpsilon) return;
        if (relay == null)
        {
            missingEnergy += amount;
            return;
        }

        reservations.TryGetValue(relay, out var reserved);
        var available = Mathf.Max(0f, relay.GetPower() - reserved);
        if (available + EnergyEpsilon < amount)
        {
            missingEnergy += amount - available;
            reservations[relay] = relay.GetPower();
            return;
        }

        reservations[relay] = reserved + amount;
    }

    private static bool ConsumePlannedEnergy(TeleportQuote quote, out string failReason)
    {
        failReason = "";
        return Consume(quote.SourceRelay, quote.SourceCost, ref failReason)
            && Consume(quote.TargetRelay, quote.TargetCost, ref failReason);
    }

    private static bool Consume(PowerRelay? relay, float amount, ref string failReason)
    {
        if (amount <= EnergyEpsilon) return true;
        if (relay == null)
        {
            failReason = L.Get("InferiusQoL.Teleport.NotPowered");
            return false;
        }

        relay.ConsumeEnergy(amount, out var consumed);
        if (consumed + EnergyEpsilon >= amount) return true;

        failReason = L.Get("InferiusQoL.Teleport.EnergyNeeded", amount - consumed);
        return false;
    }

    private static string GetDistanceDirectionText(Vector3 source, Vector3 destination)
    {
        var direction = destination - source;
        var distance = Mathf.RoundToInt(direction.magnitude);
        var horizontal = new Vector2(direction.x, direction.z);
        var bearing = GetCompassDirection(horizontal);
        var vertical = Mathf.RoundToInt(Mathf.Abs(direction.y));
        var height = vertical > 0 ? L.Get("InferiusQoL.Teleport.Height", vertical, direction.y > 0f ? L.Get("InferiusQoL.Teleport.Up") : L.Get("InferiusQoL.Teleport.Down")) : "";
        return $"{distance}m {bearing}{height}";
    }

    private static string GetCompassDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude <= 0.01f) return L.Get("InferiusQoL.Teleport.Nearby");

        var angle = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
        if (angle < 0f) angle += 360f;

        string[] directions =
        {
            "N", "NNE", "NE", "ENE",
            "E", "ESE", "SE", "SSE",
            "S", "SSW", "SW", "WSW",
            "W", "WNW", "NW", "NNW",
        };
        var index = Mathf.RoundToInt(angle / 22.5f) % directions.Length;
        return L.Get("InferiusQoL.Teleport.Compass." + directions[index]);
    }

    public readonly struct TeleportQuote
    {
        public readonly float Distance;
        public readonly float SourceCost;
        public readonly float TargetCost;
        public readonly PowerRelay? SourceRelay;
        public readonly PowerRelay? TargetRelay;
        public readonly bool Free;

        public float TotalCost => SourceCost + TargetCost;

        public TeleportQuote(
            float distance,
            float sourceCost,
            float targetCost,
            PowerRelay? sourceRelay,
            PowerRelay? targetRelay,
            bool free)
        {
            Distance = distance;
            SourceCost = sourceCost;
            TargetCost = targetCost;
            SourceRelay = sourceRelay;
            TargetRelay = targetRelay;
            Free = free;
        }
    }
}
