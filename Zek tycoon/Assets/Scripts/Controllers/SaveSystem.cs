using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }
    private string savePath;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        savePath = Path.Combine(Application.persistentDataPath, "savegame.json");
    }

    public void SaveGame()
    {
        SaveData data = LoadGame() ?? new SaveData();

        if (EconomyManager.Instance != null)
        {
            data.money = EconomyManager.Instance.money;
        }

        data.lastExitTime = DateTime.UtcNow.ToString("o");

        if (WorkshopManager.Instance != null)
        {
            List<WorkshopSaveData> currentWorkshops = WorkshopManager.Instance.GetWorkshopsSaveData();
            if (currentWorkshops != null && currentWorkshops.Count > 0)
            {
                data.workshops = currentWorkshops;
            }
        }
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(savePath, json);
        Debug.Log("[SaveSystem] Гру успішно збережено!");
    }

    public SaveData LoadGame()
    {
        if (!File.Exists(savePath)) return null;

        try
        {
            string json = File.ReadAllText(savePath);
            Debug.Log("[SaveSystem] читання збереження");
            return JsonUtility.FromJson<SaveData>(json);
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveSystem] Помилка читання збереження: {e.Message}");
            return null;
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus) SaveGame();
    }

    private void OnApplicationQuit()
    {
        SaveGame();
    }
}