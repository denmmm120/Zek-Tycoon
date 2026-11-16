using UnityEngine;
using UnityEngine.UI;

public class Conveyor : MonoBehaviour
{
    [Header("Run prisoner")]
    public ZekWorker worker;
    public GameObject workButton;

    // У спрайта кнопки є прозорі поля: сама кнопка займає приблизно цю частку висоти картинки
    private const float BUTTON_VISIBLE_HEIGHT = 0.62f;
    private const float BUTTON_GAP = 0.03f;

    private bool isAutomated;
    private bool clickHooked;

    private void Awake()
    {
        AutoSetup();
    }

    /// <summary>
    /// Сам знаходить і з'єднує зека, дерево, склад і кнопку, якщо їх не призначили в інспекторі.
    /// Завдяки цьому конвеєр працює в будь-якому цеху, навіть якщо його забули налаштувати в сцені.
    /// </summary>
    public void AutoSetup()
    {
        // 1. Кнопка запуску
        Button button = workButton != null ? workButton.GetComponent<Button>() : null;
        if (button == null)
        {
            button = GetComponentInChildren<Button>(true);
            if (button != null) workButton = button.gameObject;
        }

        // 2. Зек
        if (worker == null) worker = GetComponentInChildren<ZekWorker>(true);
        if (worker == null)
        {
            Transform zek = FindZekObject();
            if (zek != null) worker = zek.gameObject.AddComponent<ZekWorker>();
        }

        // 3. Дерево і склад для зека
        if (worker != null)
        {
            ResourceNode tree = GetComponentInChildren<ResourceNode>(true);
            ConveyorStorage storage = GetComponentInChildren<ConveyorStorage>(true);
            worker.SetPoints(tree != null ? tree.transform : null, storage != null ? storage.transform : null);
        }

        // 4. Натискання кнопки запускає зека (якщо це ще не призначено в інспекторі)
        if (button != null && !clickHooked && !HasInspectorClick(button))
        {
            button.onClick.AddListener(OnWorkButtonClicked);
            clickHooked = true;
        }

        if (workButton != null)
        {
            // Анімація натискання
            if (workButton.GetComponent<ButtonPressEffect>() == null)
                workButton.AddComponent<ButtonPressEffect>();

            // На новій картинці кнопки напис уже намальований — текст поверх неї не потрібен
            foreach (var label in workButton.GetComponentsInChildren<TMPro.TMP_Text>(true))
                label.gameObject.SetActive(false);
        }
    }

    // Зек — це об'єкт зі спрайтом і колайдером, який не є деревом чи складом
    private Transform FindZekObject()
    {
        foreach (var col in GetComponentsInChildren<Collider2D>(true))
        {
            if (col.GetComponent<SpriteRenderer>() == null) continue;
            if (col.GetComponent<ResourceNode>() != null || col.GetComponent<ConveyorStorage>() != null) continue;
            return col.transform;
        }
        return null;
    }

    private bool HasInspectorClick(Button button)
    {
        int count = button.onClick.GetPersistentEventCount();
        for (int i = 0; i < count; i++)
        {
            if (button.onClick.GetPersistentTarget(i) == this &&
                button.onClick.GetPersistentMethodName(i) == nameof(OnWorkButtonClicked))
                return true;
        }
        return false;
    }

    /// <summary>Ставить кнопку запуску одразу над складом (викликає ZekWorker після розстановки складу на екрані).</summary>
    public void PlaceWorkButtonAbove(Bounds storageBounds)
    {
        if (workButton == null) return;

        var rect = workButton.transform as RectTransform;
        float worldHeight = rect != null ? rect.rect.height * rect.lossyScale.y : 1f;
        float y = storageBounds.max.y + worldHeight * BUTTON_VISIBLE_HEIGHT * 0.5f + BUTTON_GAP;

        workButton.transform.position = new Vector3(storageBounds.center.x, y, workButton.transform.position.z);
    }

    public void OnWorkButtonClicked()
    {
        if (worker != null)
            worker.SendToWork();
        else
            Debug.LogWarning($"[Conveyor] На {name} не підключено ZekWorker");
    }

    /// <summary>Вмикає/вимикає автоматичну роботу (коли в цеху є охоронець).</summary>
    public void SetAutomated(bool automated)
    {
        isAutomated = automated;
        if (workButton != null) workButton.SetActive(!automated);
    }

    public void AutoDispatchInmates()
    {
        if (!isAutomated) SetAutomated(true);
        if (worker != null) worker.SendToWork();
    }
}
