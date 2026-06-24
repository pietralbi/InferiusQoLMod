namespace InferiusQoL.Features.Audio;

using System;
using System.Collections;
using System.IO;
using InferiusQoL.Logging;
using UWE;
using UnityEngine;
using UnityEngine.Networking;

internal static class ScannerModuleAudio
{
    private const string ClipFileName = "Scanner_loop.ogg";

    private static AudioClip? _clip;
    private static bool _loadStarted;
    private static bool _loadFailed;

    internal static void Init()
    {
        EnsureLoaded();
    }

    internal static void Play(GameObject source, float volume)
    {
        if (source == null)
        {
            return;
        }

        if (_clip == null)
        {
            EnsureLoaded();
            return;
        }

        var audio = source.AddComponent<AudioSource>();
        audio.clip = _clip;
        audio.volume = Mathf.Clamp01(volume);
        audio.pitch = 1f;
        audio.panStereo = 0f;
        audio.spatialBlend = 0f;
        audio.playOnAwake = false;
        audio.loop = false;
        audio.Play();
        UnityEngine.Object.Destroy(audio, _clip.length + 0.25f);
    }

    private static void EnsureLoaded()
    {
        if (_clip != null || _loadStarted || _loadFailed)
        {
            return;
        }

        _loadStarted = true;
        CoroutineHost.StartCoroutine(LoadClipAsync());
    }

    private static IEnumerator LoadClipAsync()
    {
        var path = Path.Combine(ModDirectory, "Assets", ClipFileName);
        if (!File.Exists(path))
        {
            _loadFailed = true;
            QoLLog.Warning(Category.MobileScanner, $"Scanner module audio missing. Expected '{path}'.");
            yield break;
        }

        using (var request = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, AudioType.OGGVORBIS))
        {
            yield return request.SendWebRequest();

#pragma warning disable CS0618
            if (request.isNetworkError || request.isHttpError)
#pragma warning restore CS0618
            {
                _loadFailed = true;
                QoLLog.Warning(Category.MobileScanner, $"Failed to load scanner module audio '{path}': {request.error}");
                yield break;
            }

            _clip = DownloadHandlerAudioClip.GetContent(request);
            if (_clip == null)
            {
                _loadFailed = true;
                QoLLog.Warning(Category.MobileScanner, $"Scanner module audio '{path}' loaded as null.");
                yield break;
            }

            _clip.name = "InferiusScannerModuleLoop";
            QoLLog.Info(Category.MobileScanner, $"Loaded scanner module audio '{ClipFileName}' ({_clip.length:0.##}s).");
        }
    }

    private static string ModDirectory =>
        Path.GetDirectoryName(typeof(Plugin).Assembly.Location) ?? ".";
}
