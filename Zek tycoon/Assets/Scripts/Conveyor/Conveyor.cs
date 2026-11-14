using UnityEngine;

public class Conveyor : MonoBehaviour
{
    [Header("Run prisoner")]
    public ZekWorker worker;
    public GameObject workButton;

    private bool isAutomated;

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
