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
            data.gems = EconomyManager.Instance.gems;
            data.totalPrisoners = EconomyManager.Instance.totalPrisoners;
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
    }

    public SaveData LoadGame()
    {
        if (!File.Exists(savePath)) return null;

        try
        {
            string json = File.ReadAllText(savePath);
            return JsonUtility.FromJson<SaveData>(json);
        }
        catch (Exception e)
        {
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