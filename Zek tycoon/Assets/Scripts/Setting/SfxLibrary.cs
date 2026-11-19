using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Звуки гри. Файл лежить у Assets/Resources/Sfx.asset — гра завантажує його сама.
/// Щоб замінити звук, перетягніть сюди інший AudioClip.
/// </summary>
[CreateAssetMenu(fileName = "Sfx", menuName = "Tycoon/Sfx Library")]
public class SfxLibrary : ScriptableObject
{
    private const string RESOURCE = "Sfx";

    [Header("Фонова музика (грає в усіх сценах)")]
    public AudioClip music;
    [Range(0f, 1f)] public float musicVolume = 1f;

    [Header("Натискання будь-якої кнопки")]
    public AudioClip click;
    [Range(0f, 1f)] public float clickVolume = 1f;

    [Header("Монетка: зек приніс дрова на склад")]
    public AudioClip coin;
    [Range(0f, 1f)] public float coinVolume = 1f;

    [Header("Постріл охоронця")]
    public AudioClip shooting;
    [Range(0f, 1f)] public float shootingVolume = 1f;

    [Header("Свисток: зек тікає")]
    public AudioClip escape;
    [Range(0f, 1f)] public float escapeVolume = 1f;

    private static SfxLibrary cached;
    private static bool isLoaded;

    public static SfxLibrary Default
    {
        get
        {
            if (!isLoaded)
            {
                cached = Resources.Load<SfxLibrary>(RESOURCE);
                isLoaded = true;
                if (cached == null) Debug.LogWarning("[Sfx] Не знайдено Assets/Resources/Sfx.asset — звуків не буде");
            }
            return cached;
        }
    }
}

/// <summary>
/// Програє короткі звуки. Гучність береться з повзунка SFX у налаштуваннях.
/// Звуки цехів (монетка, постріл, свисток) чутно лише тоді, коли їхнє джерело на екрані —
/// інакше всі цехи в'язниці звучали б одночасно.
/// </summary>
public static class Sfx
{
    private const float MIN_COIN_INTERVAL = 0.08f; // кілька зеків здають дрова одночасно — не накладаємо звук сам на себе
    private const float SCREEN_MARGIN = 0.05f;

    private static AudioSource source;
    private static float lastCoinTime = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        EnsureSource();
        Music.Start();
    }

    private static AudioSource EnsureSource()
    {
        if (source != null) return source;

        var go = new GameObject("SfxPlayer");
        Object.DontDestroyOnLoad(go);

        source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f; // 2D: гучність не залежить від відстані до камери

        go.AddComponent<SfxClickListener>();
        return source;
    }

    private static void Play(AudioClip clip, float volume)
    {
        if (clip == null) return;

        float finalVolume = volume * GameAudioSettings.SfxVolume;
        if (finalVolume <= 0f) return;

        EnsureSource().PlayOneShot(clip, finalVolume);
    }

    private static bool IsOnScreen(Vector3 worldPosition)
    {
        Camera cam = Camera.main;
        if (cam == null) return true;

        Vector3 view = cam.WorldToViewportPoint(worldPosition);
        return view.x >= -SCREEN_MARGIN && view.x <= 1f + SCREEN_MARGIN &&
               view.y >= -SCREEN_MARGIN && view.y <= 1f + SCREEN_MARGIN;
    }

    public static void PlayClick()
    {
        SfxLibrary library = SfxLibrary.Default;
        if (library != null) Play(library.click, library.clickVolume);
    }

    public static void PlayCoin(Vector3 worldPosition)
    {
        SfxLibrary library = SfxLibrary.Default;
        if (library == null || !IsOnScreen(worldPosition)) return;
        if (Time.unscaledTime - lastCoinTime < MIN_COIN_INTERVAL) return;

        lastCoinTime = Time.unscaledTime;
        Play(library.coin, library.coinVolume);
    }

    public static void PlayShot(Vector3 worldPosition)
    {
        SfxLibrary library = SfxLibrary.Default;
        if (library != null && IsOnScreen(worldPosition)) Play(library.shooting, library.shootingVolume);
    }

    public static void PlayEscape(Vector3 worldPosition)
    {
        SfxLibrary library = SfxLibrary.Default;
        if (library != null && IsOnScreen(worldPosition)) Play(library.escape, library.escapeVolume);
    }
}

/// <summary>
/// Фонова музика. Грає з одного об'єкта, який живе між сценами, тому не переривається при переході
/// у в'язницю чи на карту. Гучність береться з повзунка Music у налаштуваннях.
/// </summary>
public static class Music
{
    private static AudioSource source;
    private static bool isSubscribed;

    public static void Start()
    {
        SfxLibrary library = SfxLibrary.Default;
        if (library == null || library.music == null) return;

        if (source == null)
        {
            var go = new GameObject("MusicPlayer");
            Object.DontDestroyOnLoad(go);

            source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.clip = library.music;
        }

        if (!isSubscribed)
        {
            isSubscribed = true;
            GameAudioSettings.OnVolumeChanged += ApplyVolume;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        ApplyVolume();
        SilenceSceneMusic();
        if (!source.isPlaying) source.Play();
    }

    private static void ApplyVolume()
    {
        SfxLibrary library = SfxLibrary.Default;
        if (source == null || library == null) return;
        source.volume = library.musicVolume * GameAudioSettings.MusicVolume;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (source == null) return;
        SilenceSceneMusic();
    }

    // У сценах може стояти власний AudioSource з тією самою музикою (AudioManager) —
    // вимикаємо його, щоб музика не грала двічі й слухалась повзунка гучності.
    private static void SilenceSceneMusic()
    {
        foreach (AudioSource other in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
        {
            if (other == source || other.clip != source.clip) continue;
            other.Stop();
            other.enabled = false;
        }
    }
}

/// <summary>
/// Звук натискання для всіх кнопок гри одразу: ловить дотик і перевіряє, чи під пальцем є активна кнопка.
/// Так звук мають і кнопки зі сцен, і створені під час гри — нічого не треба підключати вручну.
/// </summary>
public class SfxClickListener : MonoBehaviour
{
    private void Update()
    {
        if (!PointerUtil.PressedThisFrame) return;

        GameObject top = PointerUtil.GetTopUI(PointerUtil.ScreenPosition);
        if (top == null) return;

        Button button = top.GetComponentInParent<Button>();
        if (button != null && button.IsInteractable()) Sfx.PlayClick();
    }
}
