using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Відгук на дії гравця: коротка вібрація і «підстрибування» об'єкта.</summary>
public static class Feedback
{
    public const string VibrationKey = "Vibration";

    public static bool VibrationEnabled
    {
        get => PlayerPrefs.GetInt(VibrationKey, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(VibrationKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Покупка або покращення: вібрація + підстрибування цілі.</summary>
    public static void Purchase(Transform target)
    {
        Vibrate(35);
        Punch(target, 0.18f);
    }

    public static void Tap(Transform target)
    {
        Vibrate(15);
        Punch(target, 0.1f);
    }

    public static void Punch(Transform target, float amount = 0.15f, float duration = 0.28f)
    {
        if (target == null || !target.gameObject.activeInHierarchy) return;
        PunchScale punch = target.GetComponent<PunchScale>();
        if (punch == null) punch = target.gameObject.AddComponent<PunchScale>();
        punch.Play(amount, duration);
    }

    public static void Vibrate(long milliseconds)
    {
        if (!VibrationEnabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
            using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
            using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, -1))
            {
                vibrator.Call("vibrate", effect);
            }
        }
        catch (Exception)
        {
            Handheld.Vibrate();
        }
#elif UNITY_IOS && !UNITY_EDITOR
        Handheld.Vibrate();
#endif
    }
}

/// <summary>
/// Справжній (незбільшений) масштаб об'єкта. Запам'ятовується один раз — до першої анімації.
/// Підстрибування і пульсація беруть розмір звідси, тож не «запам'ятовують» збільшений масштаб одна одної
/// (через це кнопка «Нагороди» лишалась збільшеною після туторіалу).
/// </summary>
[DisallowMultipleComponent]
public class RestScale : MonoBehaviour
{
    private Vector3 value;

    public static Vector3 Of(Transform target)
    {
        RestScale rest = target.GetComponent<RestScale>();
        if (rest == null)
        {
            rest = target.gameObject.AddComponent<RestScale>();
            rest.value = target.localScale;
        }
        return rest.value;
    }
}

/// <summary>Швидке збільшення й повернення масштабу. Додається до об'єкта автоматично.</summary>
public class PunchScale : MonoBehaviour
{
    private Vector3 baseScale;
    private bool hasBase;
    private Coroutine routine;

    public void Play(float amount, float duration)
    {
        baseScale = RestScale.Of(transform);
        hasBase = true;
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Animate(amount, Mathf.Max(0.05f, duration)));
    }

    private IEnumerator Animate(float amount, float duration)
    {
        float time = 0f;
        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(time / duration);
            float scale = 1f + amount * Mathf.Sin(t * Mathf.PI) * (1f - t * 0.5f);
            transform.localScale = baseScale * scale;
            yield return null;
        }
        transform.localScale = baseScale;
        routine = null;
    }

    private void OnDisable()
    {
        if (hasBase) transform.localScale = baseScale;
        routine = null;
    }
}

/// <summary>
/// Безперервна «пульсація» кнопки: так туторіал показує, що саме треба натиснути.
/// Якщо на кнопці є ButtonPressEffect, пульсація йде через нього, щоб анімації не заважали одна одній.
/// </summary>
public class PulseScale : MonoBehaviour
{
    private const float Amount = 0.12f;
    private const float Speed = 6f;

    private ButtonPressEffect press;
    private Vector3 baseScale;
    private float time;

    public static void Begin(Transform target)
    {
        if (target == null || target.GetComponent<PulseScale>() != null) return;
        target.gameObject.AddComponent<PulseScale>();
    }

    public static void End(Transform target)
    {
        if (target == null) return;
        PulseScale pulse = target.GetComponent<PulseScale>();
        if (pulse != null) Destroy(pulse);
    }

    private void Awake()
    {
        press = GetComponent<ButtonPressEffect>();
        baseScale = RestScale.Of(transform);
    }

    private void Update()
    {
        time += Time.unscaledDeltaTime;
        float factor = 1f + Amount * (0.5f + 0.5f * Mathf.Sin(time * Speed));
        if (press != null) press.Pulse = factor;
        else transform.localScale = baseScale * factor;
    }

    private void OnDestroy()
    {
        if (press != null) press.Pulse = 1f;
        else if (this != null && transform != null) transform.localScale = baseScale;
    }
}

/// <summary>Цифра доходу, що вилітає над складом разом із монеткою.</summary>
public class FloatingText : MonoBehaviour
{
    private const float Duration = 1.1f;
    private const float Rise = 0.9f;
    private const float FontSize = 3.2f;

    private TextMeshPro label;
    private Vector3 start;
    private float time;

    public static void Spawn(Vector3 position, string text, Color color, int sortingLayerId, int sortingOrder)
    {
        var go = new GameObject("FloatingText");
        go.transform.position = position;

        var floating = go.AddComponent<FloatingText>();
        floating.start = position;

        var label = go.AddComponent<TextMeshPro>();
        label.text = text;
        label.fontSize = FontSize;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = color;
        label.outlineColor = new Color32(40, 25, 10, 255);
        label.outlineWidth = 0.25f;
        label.rectTransform.sizeDelta = new Vector2(4f, 1f);
        label.sortingLayerID = sortingLayerId;
        label.sortingOrder = sortingOrder;
        floating.label = label;
    }

    private void Update()
    {
        time += Time.deltaTime;
        float t = Mathf.Clamp01(time / Duration);

        transform.position = start + Vector3.up * (Rise * (1f - (1f - t) * (1f - t)));
        float scale = t < 0.15f ? Mathf.Lerp(0.6f, 1.1f, t / 0.15f) : Mathf.Lerp(1.1f, 1f, (t - 0.15f) / 0.85f);
        transform.localScale = Vector3.one * scale;

        Color color = label.color;
        color.a = t < 0.6f ? 1f : Mathf.InverseLerp(1f, 0.6f, t);
        label.color = color;

        if (t >= 1f) Destroy(gameObject);
    }
}

/// <summary>
/// Дохід за секунду — одне число для всіх сцен (верхня панель, таблиця лідерів, набори монет у магазині):
/// автоматичний дохід усіх в'язниць (цехи з охоронцями) × буст доходу + те, що гравець заробляє зараз вручну (RUN).
/// </summary>
public static class IncomeRate
{
    private const float Window = 15f;
    private static readonly Queue<(float time, double amount)> samples = new Queue<(float, double)>();
    private static double sum;

    /// <summary>Гроші за здані дрова. Цехи з охоронцем рахуються в автоматичному доході, тож тут — лише ручна робота.</summary>
    public static void Register(double amount, bool automated = false)
    {
        if (amount <= 0 || automated) return;
        samples.Enqueue((Time.unscaledTime, amount));
        sum += amount;
    }

    /// <summary>Єдиний дохід за секунду для всіх сцен.</summary>
    public static double TotalPerSecond =>
        AutomatedPerSecond * Boosts.GetMultiplier(BoostType.Income) + ManualPerSecond;

    /// <summary>Автоматичний дохід усіх в'язниць: поточна рахується наживо, інші — зі збереження.</summary>
    public static double AutomatedPerSecond
    {
        get
        {
            SaveData data = SaveSystem.Instance != null ? SaveSystem.Instance.Data : null;
            double total = WorkshopManager.Instance != null ? WorkshopManager.Instance.GetAutomatedIncomePerSecond() : 0;
            if (data == null || data.prisons == null) return total;

            string current = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            bool inPrison = WorkshopManager.Instance != null;
            foreach (var prison in data.prisons)
                if (prison != null && (!inPrison || prison.sceneName != current)) total += prison.automatedIncomePerSecond;
            return total;
        }
    }

    /// <summary>Ручний дохід: ковзне середнє по дровах, зданих без охоронця за останні секунди.</summary>
    public static double ManualPerSecond
    {
        get
        {
            float now = Time.unscaledTime;
            while (samples.Count > 0 && now - samples.Peek().time > Window)
                sum -= samples.Dequeue().amount;
            if (samples.Count == 0) { sum = 0; return 0; }

            float span = Mathf.Max(5f, Mathf.Min(Window, now - samples.Peek().time + 1f));
            return Math.Max(0, sum / span);
        }
    }
}

/// <summary>
/// Підсвічування доступних покупок: кнопка яскрава, коли грошей вистачає, і сіра, коли ні.
/// Вішається на кнопку з коду: AffordableTint.Attach(button, () => ціна, () => чи є що купувати).
/// </summary>
public class AffordableTint : MonoBehaviour
{
    private static readonly Color Dim = new Color(0.5f, 0.5f, 0.5f, 1f);
    private const float Interval = 0.2f;

    private Func<bool> canAfford;
    private readonly List<(Graphic graphic, Color color)> saved = new List<(Graphic, Color)>();
    private bool dimmed;
    private float timer;

    public static AffordableTint Attach(Component target, Func<bool> canAfford)
    {
        if (target == null || canAfford == null) return null;
        AffordableTint tint = target.GetComponent<AffordableTint>();
        if (tint == null) tint = target.gameObject.AddComponent<AffordableTint>();
        tint.canAfford = canAfford;
        tint.timer = Interval;
        return tint;
    }

    public static Func<bool> Money(Func<double> cost) =>
        () => EconomyManager.Instance != null && EconomyManager.Instance.money >= cost();

    public static Func<bool> Gems(Func<int> cost) =>
        () => EconomyManager.Instance != null && EconomyManager.Instance.gems >= cost();

    private void OnDisable()
    {
        SetDimmed(false);
    }

    private void Update()
    {
        timer += Time.unscaledDeltaTime;
        if (timer < Interval) return;
        timer = 0f;

        bool affordable;
        try { affordable = canAfford == null || canAfford(); }
        catch (Exception) { affordable = true; }
        SetDimmed(!affordable);
    }

    private void SetDimmed(bool dim)
    {
        if (dim == dimmed) return;
        dimmed = dim;

        if (dim)
        {
            saved.Clear();
            foreach (Graphic graphic in GetComponentsInChildren<Graphic>(true))
            {
                if (graphic == null) continue;
                saved.Add((graphic, graphic.color));
                Color c = graphic.color;
                graphic.color = new Color(c.r * Dim.r, c.g * Dim.g, c.b * Dim.b, c.a);
            }
        }
        else
        {
            foreach (var (graphic, color) in saved)
                if (graphic != null) graphic.color = new Color(color.r, color.g, color.b, graphic.color.a);
            saved.Clear();
        }
    }
}
