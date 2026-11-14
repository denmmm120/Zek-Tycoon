using UnityEngine;

/// <summary>
/// Повісьте на об'єкт з AudioSource, щоб його гучність керувалась повзунком Music або SFX у налаштуваннях.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class AudioVolume : MonoBehaviour
{
    public enum Category { Music, Sfx }

    [SerializeField] private Category category = Category.Sfx;
    [SerializeField, Range(0f, 1f)] private float baseVolume = 1f;

    private AudioSource source;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        GameAudioSettings.OnVolumeChanged += Apply;
        Apply();
    }

    private void OnDisable()
    {
        GameAudioSettings.OnVolumeChanged -= Apply;
    }

    private void Apply()
    {
        if (source == null) return;
        float volume = category == Category.Music ? GameAudioSettings.MusicVolume : GameAudioSettings.SfxVolume;
        source.volume = baseVolume * volume;
    }
}
