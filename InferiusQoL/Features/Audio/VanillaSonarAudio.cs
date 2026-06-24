namespace InferiusQoL.Features.Audio;

using System;
using HarmonyLib;
using InferiusQoL.Logging;
using UnityEngine;

internal static class VanillaSonarAudio
{
    private const string SeamothBankName = "Seamoth";
    private const string SeamothSonarAssetName = "sonar_loop";
    private const string SeamothSonarPath = "event:/sub/seamoth/sonar_loop";
    private const string SeamothSonarId = "{0c03d651-e29e-43cd-82c4-9865ccddb758}";

    private static bool _seamothBankLoadAttempted;
    private static FMODAsset? _seamothSonarAsset;

    internal static void Play(FMODAsset asset, Vector3 position, float volume = 1f)
    {
        if (asset == null)
        {
            QoLLog.Warning(Category.Core, "VanillaSonarAudio.Play skipped: asset is null.");
            return;
        }

        EnsureSeamothBankLoaded();
        FMODUWE.PlayOneShot(asset, position, volume);
    }

    internal static FMODAsset GetSeamothSonarAsset()
    {
        if (_seamothSonarAsset != null)
        {
            return _seamothSonarAsset;
        }

        _seamothSonarAsset = ScriptableObject.CreateInstance<FMODAsset>();
        _seamothSonarAsset.name = SeamothSonarAssetName;
        _seamothSonarAsset.path = SeamothSonarPath;
        _seamothSonarAsset.id = SeamothSonarId;
        return _seamothSonarAsset;
    }

    private static void EnsureSeamothBankLoaded()
    {
        if (_seamothBankLoadAttempted)
        {
            return;
        }

        _seamothBankLoadAttempted = true;
        try
        {
            var runtimeManager = AccessTools.TypeByName("FMODUnity.RuntimeManager");
            if (runtimeManager == null)
            {
                QoLLog.Warning(Category.Core, "Could not find FMODUnity.RuntimeManager; Seamoth sonar bank was not explicitly loaded.");
                return;
            }

            var loadBankWithSamples = AccessTools.Method(runtimeManager, "LoadBank", new[] { typeof(string), typeof(bool) });
            if (loadBankWithSamples != null)
            {
                loadBankWithSamples.Invoke(null, new object[] { SeamothBankName, true });
                return;
            }

            var loadBank = AccessTools.Method(runtimeManager, "LoadBank", new[] { typeof(string) });
            if (loadBank != null)
            {
                loadBank.Invoke(null, new object[] { SeamothBankName });
                return;
            }

            QoLLog.Warning(Category.Core, "Could not find FMODUnity.RuntimeManager.LoadBank; Seamoth sonar bank was not explicitly loaded.");
        }
        catch (Exception ex)
        {
            var detail = ex.InnerException?.Message ?? ex.Message;
            QoLLog.Warning(Category.Core, $"Failed to explicitly load Seamoth sonar bank: {detail}");
        }
    }

}
