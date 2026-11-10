using UnityEngine;

public class ConveyorLineController : MonoBehaviour
{
    [Header("Посилання")]
    public ZekWorker worker;          
    public GameObject workButtonUI;   

    public void OnWorkButtonClicked()
    {
        if (worker != null)
        {
            worker.SendToWork();
        }
    }

    // УБРАТЬ
    public void HireGuard()
    {
        if (worker != null)
        {
            worker.hasGuard = true;
            worker.SendToWork(); 
        }

        if (workButtonUI != null) workButtonUI.SetActive(false);
    }
}