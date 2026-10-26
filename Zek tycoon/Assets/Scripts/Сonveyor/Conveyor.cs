using UnityEngine;

public class Conveyor : MonoBehaviour
{
    public ZekWorker worker;
    public GameObject workButton; // Кнопка над зеком

    // Викликається при ручному натисканні на кнопку гравцем
    public void OnWorkButtonClicked()
    {
        if (worker != null)
        {
            worker.SendToWork();
        }
    }

    // Викликається автоматично з Workshop.cs кожного кадру, якщо є наглядач
    public void AutoDispatchInmates()
    {
        // Ховаємо кнопку, бо робітник тепер працює сам
        if (workButton != null && workButton.activeSelf)
        {
            workButton.SetActive(false);
        }

        if (worker != null)
        {
            worker.SendToWork();
        }
    }
}