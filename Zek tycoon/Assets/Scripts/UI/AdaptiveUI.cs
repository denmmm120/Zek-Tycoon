using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Підлаштовує інтерфейс під планшети й широкі екрани.
/// 1. Усі екранні Canvas масштабуються в режимі Expand з еталоном 1:2 (наприклад, 800×1600).
///    На телефонах 20:9 нічого не змінюється, а на планшетах інтерфейс більше не роздувається на півекрана.
/// 2. На карті кнопки в'язниць вміщаються в область під верхньою панеллю.
/// </summary>
public class AdaptiveUI : MonoBehaviour
{
    /// <summary>Висота еталонного екрана відносно ширини (2 = 1:2, як у сучасного телефона).</summary>
    public const float ReferenceAspect = 2f;

    private const string MapMarker = "ButtonPrison_1";
    private const string MapContainerName = "MapFit";
    private const float MapMargin = 40f;

    /// <summary>Яку частину верхнього відступу безпечної зони брати (1 — повністю, менше — панель вище).</summary>
    private const float TopSafeAreaFactor = 0.7f;

    private static AdaptiveUI instance;
    private Vector2Int lastScreen;
    private Rect lastSafeArea;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        if (instance != null) return;
        var go = new GameObject("AdaptiveUI");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<AdaptiveUI>();
    }

    private void Awake()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        Refresh();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Refresh();

    private void Update()
    {
        // Поворот екрана або зміна вікна в редакторі
        var screen = new Vector2Int(Screen.width, Screen.height);
        if (screen != lastScreen || Screen.safeArea != lastSafeArea) Refresh();
    }

    private void Refresh()
    {
        lastScreen = new Vector2Int(Screen.width, Screen.height);
        lastSafeArea = Screen.safeArea;
        ApplyScalers();
        StopAllCoroutines();
        StartCoroutine(FitMapNextFrame());
    }

    // ---------- Масштаб Canvas ----------

    public static void Apply(CanvasScaler scaler)
    {
        if (scaler == null || scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) return;
        Canvas canvas = scaler.GetComponent<Canvas>();
        if (canvas == null || !canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace) return;

        float width = scaler.referenceResolution.x;
        if (width <= 0f) return;
        scaler.referenceResolution = new Vector2(width, width * ReferenceAspect);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
    }

    private static void ApplyScalers()
    {
        foreach (CanvasScaler scaler in FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include))
            Apply(scaler);
    }

    // ---------- Карта ----------

    private IEnumerator FitMapNextFrame()
    {
        yield return null; // верхня панель і розмітка мають встигнути збудуватись
        Canvas.ForceUpdateCanvases();
        ApplySafeArea();
        Canvas.ForceUpdateCanvases();
        FitMap();
    }

    // ---------- Безпечна зона (виріз камери, Dynamic Island, смужка «Додому») ----------

    /// <summary>
    /// Елементи, притиснуті до верху екрана (верхня панель, «Цех 1 / 4», кнопка виходу з карти), опускаються під виріз,
    /// а притиснуті до низу (нижня панель кнопок) — піднімаються над смужкою «Додому» на iPhone.
    /// На телефонах без вирізу відступ нульовий, і нічого не змінюється.
    /// </summary>
    private static void ApplySafeArea()
    {
        Rect safe = Screen.safeArea;
        // Безпечна зона iOS включає ще й рядок стану під вирізом, тож повний відступ опускає панель занадто низько —
        // беремо лише частину, якої досить, щоб панель не заходила під Dynamic Island / чубчик
        float topPixels = Mathf.Max(0f, Screen.height - safe.yMax) * TopSafeAreaFactor;
        float bottomPixels = Mathf.Max(0f, safe.yMin);

        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            if (!canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace) continue;
            float scale = canvas.scaleFactor;
            if (scale <= 0f) continue;
            ShiftPinned((RectTransform)canvas.transform, topPixels / scale, bottomPixels / scale);
        }
    }

    private static void ShiftPinned(RectTransform parent, float top, float bottom)
    {
        foreach (Transform child in parent)
        {
            if (!(child is RectTransform rect)) continue;

            bool pinnedTop = rect.anchorMin.y >= 0.999f && rect.anchorMax.y >= 0.999f;
            bool pinnedBottom = rect.anchorMin.y <= 0.001f && rect.anchorMax.y <= 0.001f;

            if (pinnedTop || pinnedBottom)
            {
                float wanted = pinnedTop ? -top : bottom;
                SafeAreaOffset offset = rect.GetComponent<SafeAreaOffset>();
                if (offset == null) offset = rect.gameObject.AddComponent<SafeAreaOffset>();
                if (!Mathf.Approximately(offset.applied, wanted))
                {
                    rect.anchoredPosition += new Vector2(0f, wanted - offset.applied);
                    offset.applied = wanted;
                }
            }
            else if (IsFullScreen(rect))
            {
                // Повноекранний контейнер (шар вікон, група панелей) — дивимось, що притиснуто всередині нього
                ShiftPinned(rect, top, bottom);
            }
        }
    }

    private static bool IsFullScreen(RectTransform rect) =>
        rect.anchorMin.y <= 0.001f && rect.anchorMax.y >= 0.999f &&
        Mathf.Abs(rect.offsetMin.y) < 1f && Mathf.Abs(rect.offsetMax.y) < 1f;

    private static void FitMap()
    {
        GameObject marker = GameObject.Find(MapMarker);
        if (marker == null || !(marker.transform.parent is RectTransform parent)) return;

        RectTransform container = GetMapContainer(parent);
        if (container == null) return;

        // Межі вмісту (у координатах контейнера, без масштабу)
        bool any = false;
        var bounds = new Rect();
        foreach (RectTransform child in container)
        {
            if (!child.gameObject.activeSelf) continue;
            Vector2 size = Vector2.Scale(child.rect.size, child.localScale);
            var r = new Rect(child.anchoredPosition - Vector2.Scale(size, child.pivot), size);
            bounds = any ? Union(bounds, r) : r;
            any = true;
        }
        if (!any) return;

        // Доступна область: від низу Canvas до низу верхньої панелі
        Rect area = parent.rect;
        float top = area.yMax - TopBarHeightIn(parent);
        var available = Rect.MinMaxRect(area.xMin + MapMargin, area.yMin + MapMargin, area.xMax - MapMargin, top - MapMargin);
        if (available.width <= 0f || available.height <= 0f) return;

        float scale = Mathf.Min(1f, available.width / bounds.width, available.height / bounds.height);
        container.localScale = new Vector3(scale, scale, 1f);
        container.anchoredPosition = available.center - bounds.center * scale - (area.center - Vector2.zero);
    }

    // Кнопки в'язниць (усе, що прив'язано до центру Canvas) переносимо в один контейнер, який можна масштабувати
    private static RectTransform GetMapContainer(RectTransform parent)
    {
        Transform existing = parent.Find(MapContainerName);
        if (existing != null) return (RectTransform)existing;

        var movable = new List<RectTransform>();
        foreach (RectTransform child in parent)
        {
            Vector2 center = new Vector2(0.5f, 0.5f);
            if (child.anchorMin == center && child.anchorMax == center) movable.Add(child);
        }
        if (movable.Count == 0) return null;

        var go = new GameObject(MapContainerName, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var container = (RectTransform)go.transform;
        container.SetParent(parent, false);
        container.anchorMin = container.anchorMax = new Vector2(0.5f, 0.5f);
        container.pivot = new Vector2(0.5f, 0.5f);
        container.sizeDelta = Vector2.zero;
        container.SetSiblingIndex(movable[0].GetSiblingIndex());

        foreach (RectTransform child in movable) child.SetParent(container, false);
        return container;
    }

    // Скільки місця згори займає верхня панель (у координатах parent)
    private static float TopBarHeightIn(RectTransform parent)
    {
        RectTransform bar = FindTopBar();
        if (bar == null || !bar.gameObject.activeInHierarchy) return parent.rect.height * 0.18f;

        var corners = new Vector3[4];
        bar.GetWorldCorners(corners);
        Canvas barCanvas = bar.GetComponentInParent<Canvas>();
        Camera barCamera = barCanvas != null && barCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? barCanvas.worldCamera : null;
        Vector2 bottomScreen = RectTransformUtility.WorldToScreenPoint(barCamera, corners[0]);

        Canvas canvas = parent.GetComponentInParent<Canvas>();
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, bottomScreen, camera, out Vector2 local))
            return parent.rect.height * 0.18f;
        return Mathf.Max(0f, parent.rect.yMax - local.y);
    }

    private static RectTransform FindTopBar()
    {
        if (PersistentUI.Instance == null) return null;
        foreach (RectTransform rect in PersistentUI.Instance.GetComponentsInChildren<RectTransform>(true))
            if (rect.name == "ChipMoney") return rect.parent as RectTransform;
        return null;
    }

    private static Rect Union(Rect a, Rect b) =>
        Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
}

/// <summary>На скільки вже зсунуто елемент під безпечну зону — щоб при повторному застосуванні не зсувати двічі.</summary>
public class SafeAreaOffset : MonoBehaviour
{
    public float applied;
}
