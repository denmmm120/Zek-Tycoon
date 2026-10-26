using UnityEngine;

public class ConveyorLineController : MonoBehaviour
{
    [Header("Посилання")]
    public ZekWorker worker;          // Зек на цій доріжці
    public GameObject workButtonUI;   // Кнопка відправки на роботу
    public GameObject guardVisual;    // Спрайт наглядача (якщо є)

    // Прив'язуємо до кнопки "Працювати" (Push)
    public void OnWorkButtonClicked()
    {
        if (worker != null)
        {
            worker.SendToWork();
        }
    }

    // Прив'язуємо до кнопки купівлі наглядача (у майбутньому меню)
    public void HireGuard()
    {
        if (worker != null)
        {
            worker.hasGuard = true;
            worker.SendToWork(); // Змушуємо зека одразу почати цикл
        }

        // Ховаємо кнопку "Працювати", бо вона більше не потрібна
        if (workButtonUI != null) workButtonUI.SetActive(false);

        // Показуємо спрайт наглядача
        if (guardVisual != null) guardVisual.SetActive(true);
    }
}