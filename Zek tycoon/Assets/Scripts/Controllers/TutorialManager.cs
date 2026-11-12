using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class TutorialStep
{
    public string id;
    public Button targetButton;
    public GameObject[] highlightObjects;
    [TextArea] public string message;
}

public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }
    public static bool IsActive => Instance != null && Instance.isRunning;

    [Header("UI")]
    [SerializeField] private GameObject overlay;
    [SerializeField] private TextMeshProUGUI hintText;
    [SerializeField] private int overlaySortingOrder = 100;

    [Header("Steps")]
    [SerializeField] private TutorialStep[] steps;

    private bool isRunning;
    private int stepIndex = -1;
    private Button currentButton;
    private Canvas addedCanvas;
    private GraphicRaycaster addedRaycaster;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        if (overlay != null) overlay.SetActive(false);
        // Для тесту стартуємо одразу; потім додайте перевірку "чи вже пройдено"
        StartTutorial();
    }

    public void StartTutorial()
    {
        if (steps == null || steps.Length == 0) return;
        isRunning = true;
        stepIndex = -1;
        if (overlay != null) overlay.SetActive(true);
        NextStep();
    }

    private void NextStep()
    {
        ClearHighlight();
        ClearWorldHighlight();
        stepIndex++;

        if (stepIndex >= steps.Length)
        {
            FinishTutorial();
            return;
        }

        TutorialStep step = steps[stepIndex];
        if (hintText != null) hintText.text = step.message;

        currentButton = step.targetButton;
        if (currentButton != null)
        {
            Highlight(currentButton.gameObject);
            HighlightWorld(step.highlightObjects);
            currentButton.onClick.AddListener(OnTargetClicked);
        }
    }

    private void OnTargetClicked()
    {
        // Кнопка виконує свою звичайну дію + ми йдемо до наступного кроку
        NextStep();
    }

    private void Highlight(GameObject target)
    {
        // Беремо найближчий Canvas угору по ієрархії
        Canvas parentCanvas = target.GetComponentInParent<Canvas>();

        if (parentCanvas != null && parentCanvas.isRootCanvas == false)
        {
            // вкладений Canvas: піднімаємо його
            SaveAndRaise(parentCanvas);
        }
        else
        {
            // власного Canvas немає: додаємо свій
            var c = target.AddComponent<Canvas>();
            c.overrideSorting = true;
            SaveAndRaise(c);
            if (target.GetComponent<GraphicRaycaster>() == null)
                target.AddComponent<GraphicRaycaster>();
            addedComponents.Add(c);
        }
    }

    private void ClearHighlight()
    {
        if (currentButton != null)
            currentButton.onClick.RemoveListener(OnTargetClicked);

        if (addedRaycaster != null) Destroy(addedRaycaster);
        if (addedCanvas != null) Destroy(addedCanvas);

        addedRaycaster = null;
        addedCanvas = null;
        currentButton = null;
    }

    private void ClearWorldHighlight()
    {
        foreach (var s in savedRenderers)
        {
            if (s.r == null) continue;
            s.r.sortingLayerName = s.layer;
            s.r.sortingOrder = s.order;
        }
        savedRenderers.Clear();
    }

    private void FinishTutorial()
    {
        isRunning = false;
        if (overlay != null) overlay.SetActive(false);
        PlayerPrefs.SetInt("TutorialDone", 1); // або зберігайте в SaveData
    }

    private readonly List<(Renderer r, string layer, int order)> savedRenderers = new();

    private void HighlightWorld(GameObject[] objects)
    {
        if (objects == null) return;
        foreach (var obj in objects)
        {
            if (obj == null) continue;
            var rends = obj.GetComponentsInChildren<Renderer>(true);
            Debug.Log($"[Tutorial] {obj.name}: знайдено рендерерів {rends.Length}");
            foreach (var r in obj.GetComponentsInChildren<Renderer>(true))
            {
                savedRenderers.Add((r, r.sortingLayerName, r.sortingOrder));
                r.sortingLayerName = "TutorialHighlight";   // окремий верхній Sorting Layer
                r.sortingOrder += 1000;                     // зберігає порядок усередині конвеєра

            }
        }
    }
    private readonly List<(Canvas c, string layer, int order, bool ovr)> savedCanvases = new();
    private readonly List<Component> addedComponents = new();

    private void SaveAndRaise(Canvas c)
    {
        savedCanvases.Add((c, c.sortingLayerName, c.sortingOrder, c.overrideSorting));
        c.overrideSorting = true;
        c.sortingLayerName = "TutorialHighlight";
        c.sortingOrder = 0;
    }

    private void RestoreCanvases()
    {
        foreach (var s in savedCanvases)
        {
            if (s.c == null) continue;
            s.c.sortingLayerName = s.layer;
            s.c.sortingOrder = s.order;
            s.c.overrideSorting = s.ovr;
        }
        savedCanvases.Clear();

        foreach (var comp in addedComponents)
            if (comp != null) Destroy(comp);
        addedComponents.Clear();
    }
}