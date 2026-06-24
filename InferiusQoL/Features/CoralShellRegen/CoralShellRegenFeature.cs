#nullable disable
namespace InferiusQoL.Features.CoralShellRegen;

using System.Reflection;
using HarmonyLib;
using InferiusQoL;
using InferiusQoL.Config;
using InferiusQoL.Logging;
using ProtoBuf;
using UWE;
using UnityEngine;
using Object = UnityEngine.Object;

internal static class CoralShellRegenFeature
{
    private const int CoralShellPlateTechId = 3025;
    private const float SecondsPerGameDay = 1200f;

    private static readonly FieldInfo CoralKilledField = AccessTools.Field(typeof(CoralBlendWhite), "killed");
    private static readonly FieldInfo CoralDoneField = AccessTools.Field(typeof(CoralBlendWhite), "done");
    private static readonly FieldInfo CoralTimesDiedField = AccessTools.Field(typeof(CoralBlendWhite), "timesDied");
    private static readonly FieldInfo CoralUpdatingDeathFadeField = AccessTools.Field(typeof(CoralBlendWhite), "updatingDeathFade");
    private static readonly FieldInfo CoralTimeOfDeathField = AccessTools.Field(typeof(CoralBlendWhite), "timeOfDeath");

    public static bool HasTweaksAndFixes => Plugin.HasTweaksAndFixes;

    public static void ApplyRuntime()
    {
        foreach (var data in Object.FindObjectsOfType<CoralShellRegenData>())
        {
            data.ApplyProgress();
        }
    }

    public static CoralShellRegenData Ensure(LiveMixin liveMixin, bool inferExistingDead = false)
    {
        if ((Object)(object)liveMixin == (Object)null || !IsCoralShellPlate(liveMixin.gameObject))
        {
            return null;
        }

        var data = liveMixin.GetComponent<CoralShellRegenData>();
        if ((Object)(object)data == (Object)null)
        {
            data = liveMixin.gameObject.AddComponent<CoralShellRegenData>();
        }

        EnsurePersistentDeadCoral(liveMixin);
        data.Bind(liveMixin);
        if (inferExistingDead)
        {
            data.StartIfDead(liveMixin, allowVanillaHalfHealth: !HasTweaksAndFixes);
        }

        return data;
    }

    public static bool IsCoralShellPlate(GameObject gameObject)
    {
        if ((Object)(object)gameObject == (Object)null)
        {
            return false;
        }

        var techType = CraftData.GetTechType(gameObject);
        if ((int)techType == CoralShellPlateTechId)
        {
            return true;
        }

        var techTag = gameObject.GetComponent<TechTag>();
        return (Object)(object)techTag != (Object)null && (int)techTag.type == CoralShellPlateTechId;
    }

    public static float GetRegrowthDurationSeconds()
    {
        return Mathf.Clamp(InferiusConfig.Instance.CoralShellPlateRegrowthDays, 1, 10) * SecondsPerGameDay;
    }

    public static bool TryGetTime(out float time)
    {
        if ((Object)(object)DayNightCycle.main == (Object)null)
        {
            time = 0f;
            return false;
        }

        time = DayNightCycle.main.timePassedAsFloat;
        return true;
    }

    public static void ResetBleachState(CoralBlendWhite coral)
    {
        if ((Object)(object)coral == (Object)null)
        {
            return;
        }

        CoralKilledField?.SetValue(coral, false);
        CoralDoneField?.SetValue(coral, false);
        CoralTimesDiedField?.SetValue(coral, 0);
        CoralUpdatingDeathFadeField?.SetValue(coral, false);
        CoralTimeOfDeathField?.SetValue(coral, 0f);
        BehaviourUpdateUtils.Deregister(coral);

        var propertyBlock = new MaterialPropertyBlock();
        propertyBlock.SetFloat(ShaderPropertyID._Brightness, 0f);
        propertyBlock.SetFloat(ShaderPropertyID._Gray, 0f);

        var renderers = coral.GetComponentsInChildren<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].SetPropertyBlock(propertyBlock);
        }
    }

    public static void ApplyBleachState(CoralBlendWhite coral)
    {
        if ((Object)(object)coral == (Object)null)
        {
            return;
        }

        CoralKilledField?.SetValue(coral, true);
        CoralDoneField?.SetValue(coral, true);
        CoralUpdatingDeathFadeField?.SetValue(coral, false);
        CoralTimeOfDeathField?.SetValue(coral, Time.time);
        BehaviourUpdateUtils.Deregister(coral);

        var propertyBlock = new MaterialPropertyBlock();
        propertyBlock.SetFloat(ShaderPropertyID._Brightness, 0.3f);
        propertyBlock.SetFloat(ShaderPropertyID._Gray, 1f);

        var renderers = coral.GetComponentsInChildren<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].SetPropertyBlock(propertyBlock);
        }
    }

    public static void ApplyDeadHealthForMissingTweaksAndFixes(LiveMixin liveMixin)
    {
        if (HasTweaksAndFixes || (Object)(object)liveMixin == (Object)null)
        {
            return;
        }

        liveMixin.health = 0f;
    }

    public static bool BlocksHarvest(GameObject target, bool wasAlive)
    {
        var liveMixin = ResolveCoralLiveMixin(target);
        var data = Ensure(liveMixin);
        if ((Object)(object)data == (Object)null || !data.BlocksHarvest)
        {
            return false;
        }

        if (!wasAlive)
        {
            return true;
        }

        return data.WasDamageBlockedThisFrame;
    }

    public static bool BlocksDamage(LiveMixin liveMixin)
    {
        var data = Ensure(liveMixin);
        if ((Object)(object)data == (Object)null || !data.BlocksHarvest)
        {
            return false;
        }

        data.MarkDamageBlocked();
        return true;
    }

    private static LiveMixin ResolveCoralLiveMixin(GameObject target)
    {
        if ((Object)(object)target == (Object)null)
        {
            return null;
        }

        var liveMixin = target.GetComponentInParent<LiveMixin>();
        if ((Object)(object)liveMixin != (Object)null && IsCoralShellPlate(liveMixin.gameObject))
        {
            return liveMixin;
        }

        var ancestor = target.FindAncestor<LiveMixin>();
        if ((Object)(object)ancestor != (Object)null && IsCoralShellPlate(ancestor.gameObject))
        {
            return ancestor;
        }

        return null;
    }

    private static void EnsurePersistentDeadCoral(LiveMixin liveMixin)
    {
        if ((Object)(object)liveMixin?.data == (Object)null)
        {
            return;
        }

        liveMixin.data.destroyOnDeath = false;
    }

    private static bool IsVanillaDeadHalfHealth(LiveMixin liveMixin)
    {
        return !HasTweaksAndFixes
            && (Object)(object)liveMixin != (Object)null
            && liveMixin.maxHealth > 0f
            && Mathf.Approximately(liveMixin.health, liveMixin.maxHealth * 0.5f);
    }

    public static bool LooksDead(LiveMixin liveMixin)
    {
        if ((Object)(object)liveMixin == (Object)null)
        {
            return false;
        }

        if (liveMixin.health <= 0f || IsVanillaDeadHalfHealth(liveMixin))
        {
            return true;
        }

        var coral = liveMixin.GetComponent<CoralBlendWhite>();
        if ((Object)(object)coral == (Object)null)
        {
            return false;
        }

        return CoralKilledField?.GetValue(coral) is bool killed && killed;
    }
}

[ProtoContract]
public sealed class CoralShellRegenData : MonoBehaviour, IProtoEventListener
{
    [ProtoMember(1)]
    public bool isRegenerating;

    [ProtoMember(2)]
    public float startedAt;

    [ProtoMember(3)]
    public float healthAtStart;

    private LiveMixin liveMixin;
    private int lastBlockedDamageFrame = -1;

    public bool BlocksHarvest => isRegenerating;
    public bool WasDamageBlockedThisFrame => lastBlockedDamageFrame == Time.frameCount;

    public void Bind(LiveMixin mixin)
    {
        liveMixin = mixin;
        ApplyProgress();
    }

    public void MarkHarvested(LiveMixin mixin)
    {
        liveMixin = mixin;
        if (!CoralShellRegenFeature.TryGetTime(out float now))
        {
            return;
        }

        isRegenerating = true;
        startedAt = now;
        healthAtStart = Mathf.Clamp(mixin.health, 0f, mixin.maxHealth);
        QoLLog.Debug(Category.Coral, $"Coral shell plate regrowth started at health={healthAtStart:0.##}/{mixin.maxHealth:0.##}");
    }

    public void StartIfDead(LiveMixin mixin, bool allowVanillaHalfHealth)
    {
        if (isRegenerating || (Object)(object)mixin == (Object)null)
        {
            return;
        }

        bool dead = mixin.health <= 0f || (allowVanillaHalfHealth && CoralShellRegenFeature.LooksDead(mixin));
        if (!dead)
        {
            return;
        }

        MarkHarvested(mixin);
    }

    public void MarkDamageBlocked()
    {
        lastBlockedDamageFrame = Time.frameCount;
    }

    public void OnProtoSerialize(ProtobufSerializer serializer)
    {
        Normalize();
    }

    public void OnProtoDeserialize(ProtobufSerializer serializer)
    {
        Normalize();
    }

    private void Start()
    {
        liveMixin = GetComponent<LiveMixin>();
        ApplyProgress();
    }

    private void Update()
    {
        ApplyProgress();
    }

    public void ApplyProgress()
    {
        if (!isRegenerating)
        {
            return;
        }

        if ((Object)(object)liveMixin == (Object)null)
        {
            liveMixin = GetComponent<LiveMixin>();
        }

        if ((Object)(object)liveMixin == (Object)null || !CoralShellRegenFeature.TryGetTime(out float now))
        {
            return;
        }

        float duration = CoralShellRegenFeature.GetRegrowthDurationSeconds();
        float elapsed = Mathf.Max(0f, now - startedAt);
        float progress = duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
        float targetHealth = Mathf.Lerp(healthAtStart, liveMixin.maxHealth, progress);

        if (targetHealth > liveMixin.health)
        {
            liveMixin.health = Mathf.Min(targetHealth, liveMixin.maxHealth);
        }

        if (progress >= 1f || liveMixin.IsFullHealth())
        {
            liveMixin.health = liveMixin.maxHealth;
            isRegenerating = false;
            startedAt = 0f;
            healthAtStart = 0f;
            CoralShellRegenFeature.ResetBleachState(GetComponent<CoralBlendWhite>());
            QoLLog.Debug(Category.Coral, "Coral shell plate fully regrown and unbleached.");
        }
        else
        {
            CoralShellRegenFeature.ApplyBleachState(GetComponent<CoralBlendWhite>());
        }
    }

    private void Normalize()
    {
        if (!isRegenerating)
        {
            startedAt = 0f;
            healthAtStart = 0f;
        }
    }
}

[HarmonyPatch(typeof(LiveMixin), "Start")]
internal static class LiveMixin_Start_CoralShellRegen_Patch
{
    [HarmonyPostfix]
    private static void Postfix(LiveMixin __instance)
    {
        CoralShellRegenFeature.Ensure(__instance, inferExistingDead: true);
    }
}

[HarmonyPatch(typeof(CoralBlendWhite), "OnKill")]
internal static class CoralBlendWhite_OnKill_CoralShellRegen_Patch
{
    [HarmonyPostfix]
    private static void Postfix(CoralBlendWhite __instance)
    {
        var liveMixin = __instance != null ? __instance.GetComponent<LiveMixin>() : null;
        var data = CoralShellRegenFeature.Ensure(liveMixin);
        if ((Object)(object)data != (Object)null)
        {
            CoralShellRegenFeature.ApplyDeadHealthForMissingTweaksAndFixes(liveMixin);
            data.MarkHarvested(liveMixin);
        }
    }
}

[HarmonyPatch(typeof(LiveMixin), nameof(LiveMixin.TakeDamage))]
internal static class LiveMixin_TakeDamage_CoralShellRegen_Patch
{
    [HarmonyPrefix]
    private static bool Prefix(LiveMixin __instance, ref bool __result)
    {
        if (CoralShellRegenFeature.BlocksDamage(__instance))
        {
            __result = false;
            return false;
        }

        return true;
    }
}

[HarmonyPatch(typeof(Knife), "GiveResourceOnDamage")]
internal static class Knife_GiveResourceOnDamage_CoralShellRegen_Patch
{
    [HarmonyPriority(Priority.First)]
    [HarmonyPrefix]
    private static bool Prefix(GameObject target, bool wasAlive)
    {
        return !CoralShellRegenFeature.BlocksHarvest(target, wasAlive);
    }
}
