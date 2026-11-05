using UnityEngine;

public class Conveyor : MonoBehaviour
{
    [Header("Run prisoner")]
    public ZekWorker worker;
    public GameObject workButton; 

    public void OnWorkButtonClicked()
    {
        if (worker != null)
        {
            worker.SendToWork();
                        Debug.LogWarning("ПЩЩЩЩЩЩ");

        }
        else
        {
            Debug.LogWarning("Не підключено ZekWorker у скрипті Conveyor!");
        }
    }

    public void AutoDispatchInmates()
    {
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