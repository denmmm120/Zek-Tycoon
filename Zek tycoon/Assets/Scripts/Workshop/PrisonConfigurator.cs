using UnityEngine;

public class PrisonConfigurator : MonoBehaviour
{
    [Header("Active Configuration")]
    [SerializeField] private PrisonDataSO currentPrisonData;

    [Header("References to All Workshops")]
    [Tooltip("Перетягніть сюди всі 4 воркшопи зі сцени або залиште пустим, щоб скрипт знайшов їх сам")]
    [SerializeField] private Workshop[] workshops;

    private void Awake()
    {
        // Якщо масив не заповнений в інспекторі, знаходимо всі компоненти Workshop на сцені автоматично
        if (workshops == null || workshops.Length == 0)
        {
            workshops = FindObjectsOfType<Workshop>();
        }

        ApplyPrisonDataToAll();
    }

    private void ApplyPrisonDataToAll()
    {
        if (currentPrisonData == null)
        {
            Debug.LogWarning("PrisonDataSO is not assigned in PrisonConfigurator!");
            return;
        }

        // Застосовуємо налаштування до кожного воркшопа з масиву
        foreach (var workshop in workshops)
        {
            if (workshop == null) continue;

            // Шукаємо SpriteRenderer всередині воркшопа (або на самому об'єкті, або в дочірніх)
            SpriteRenderer bgRenderer = workshop.GetComponentInChildren<SpriteRenderer>();

            if (bgRenderer != null && currentPrisonData.backgroundSprite != null)
            {
                bgRenderer.sprite = currentPrisonData.backgroundSprite;
                bgRenderer.color = currentPrisonData.themeColor;
            }
        }

        // Передаємо економічні параметри до глобального менеджера економіки (якщо він є)
        if (EconomyManager.Instance != null)
        {
            EconomyManager.Instance.SetIncomeMultiplier(currentPrisonData.incomeMultiplier);
        }

        Debug.Log($"Successfully applied theme '{currentPrisonData.prisonName}' to {workshops.Length} workshops.");
    }
}