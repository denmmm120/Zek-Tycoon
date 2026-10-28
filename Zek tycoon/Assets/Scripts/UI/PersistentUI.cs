using UnityEngine;

public class PersistentUI : MonoBehaviour
{
    private void Awake()
    {
        var existingUI = FindObjectsByType<PersistentUI>(FindObjectsSortMode.None);
        if (existingUI.Length > 1)
        {
            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);
    }
}