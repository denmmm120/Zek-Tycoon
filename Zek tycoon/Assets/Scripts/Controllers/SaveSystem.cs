using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }
    private string savePath;
    private bool isResetting = false;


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

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        isResetting = false;
    }

    public void SaveGame()
    {
        if (isResetting) return;
        SaveData data = new SaveData();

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

    public void ResetGame()
    {
        isResetting = true;

        if (File.Exists(savePath))
            File.Delete(savePath);

        if (EconomyManager.Instance != null)
            EconomyManager.Instance.InitializeEconomy();

        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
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