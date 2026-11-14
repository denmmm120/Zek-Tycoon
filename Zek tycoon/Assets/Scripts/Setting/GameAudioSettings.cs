using System;
using UnityEngine;

/// <summary>Гучність музики та звуків. Значення зберігаються в PlayerPrefs.</summary>
public static class GameAudioSettings
{
    public const string MusicKey = "MusicVolume";
    public const string SfxKey = "SfxVolume";

    public static event Action OnVolumeChanged;

    public static float MusicVolume => PlayerPrefs.GetFloat(MusicKey, 1f);
    public static float SfxVolume => PlayerPrefs.GetFloat(SfxKey, 1f);

    public static void SetMusicVolume(float value)
    {
        PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value));
        PlayerPrefs.Save();
        OnVolumeChanged?.Invoke();
    }

    public static void SetSfxVolume(float value)
    {
        PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value));
        PlayerPrefs.Save();
        OnVolumeChanged?.Invoke();
    }
}
