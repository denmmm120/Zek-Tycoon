using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Збереження прогресу в JSON-файл (Application.persistentDataPath/savegame.json). Синглтон, живе в сцені Boot.
/// - Дані тримаються в пам'яті (Data, тип SaveData) і пишуться на диск: SaveGame() — одразу після важливих дій,
///   MarkDirty() — під час автозбереження раз на кілька секунд, а також при згортанні та закритті гри.
/// - Запис через тимчасовий файл, щоб збереження не зіпсувалось, якщо гра закриється посеред запису.
/// - PrestigeReset — скидання для престижу (в'язниці й гроші), ResetGame — повне скидання прогресу,
///   ApplyCloudSave — підміна даних новішою хмарною копією.
/// - MigrateIfNeeded доповнює збереження зі старих версій гри, щоб гравці нічого не втратили.
/// Для тестів: Tools → Zek Tycoon → Delete Save.
/// </summary>
public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }

    public const string FirstPrisonScene = "Prison_1";
    public const string BootScene = "Boot";
    private const string SAVE_FILE = "savegame.json";

    [SerializeField] private float autosaveInterval = 5f;

    public SaveData Data { get; private set; }

    public DateTime? PreviousSessionExitUtc { get; private set; }

    private string savePath;
    private bool isDirty;
    private bool isResetting;
    private float autosaveTimer;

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

        savePath = Path.Combine(Application.persistentDataPath, SAVE_FILE);
        Data = ReadFromDisk() ?? new SaveData();
        MigrateIfNeeded(Data);

        ReadPreviousExit();
    }

    private void ReadPreviousExit()
    {
        PreviousSessionExitUtc = TrustedTime.TryParseIso(Data.lastExitTime, out DateTime exit) ? exit : (DateTime?)null;
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        isResetting = false;
    }

    private void Update()
    {
        if (!isDirty) return;

        autosaveTimer += Time.unscaledDeltaTime;
        if (autosaveTimer >= autosaveInterval)
        {
            SaveGame();
        }
    }

    public void MarkDirty()
    {
        isDirty = true;
    }

    public SaveData LoadGame() => Data;

    public void SaveGame()
    {
        if (isResetting || Data == null) return;

        if (EconomyManager.Instance != null)
        {
            Data.money = EconomyManager.Instance.money;
            Data.gems = EconomyManager.Instance.gems;
            Data.totalPrisoners = EconomyManager.Instance.totalPrisoners;
        }

        if (WorkshopManager.Instance != null)
        {
            PrisonSaveData prison = WorkshopManager.Instance.GetPrisonSaveData();
            if (prison != null)
            {
                Data.SetPrison(prison);
                Data.lastPrisonScene = prison.sceneName;
            }
        }

        DateTime now = TrustedTime.UtcNow;
        Data.version = SaveData.CurrentVersion;
        Data.lastExitTime = TrustedTime.ToIso(now);
        Data.saveStamp = now.Ticks;

        WriteToDisk(Data);
        TrustedTime.Save();
        isDirty = false;
        autosaveTimer = 0f;
        CloudSave.Push();
    }

    public void PrestigeReset()
    {
        isResetting = true;

        Data.prisons.Clear();
        Data.lastPrisonScene = null;
        Data.money = GameBalance.Default.startingMoney + PrestigeShop.StartMoney;
        if (EconomyManager.Instance != null)
        {
            EconomyManager.Instance.ResetMoneyForPrestige();
            Data.gems = EconomyManager.Instance.gems;
        }
        if (OfflineEarningsManager.Instance != null) OfflineEarningsManager.Instance.CancelPending();

        DateTime now = TrustedTime.UtcNow;
        Data.lastExitTime = TrustedTime.ToIso(now);
        Data.saveStamp = now.Ticks;
        WriteToDisk(Data);
        CloudSave.Push(true);

        Time.timeScale = 1f;
        SceneNavigator.ResetLastPrison();
        SceneManager.LoadScene(FirstPrisonScene);
    }

    public void ApplyCloudSave(SaveData cloud)
    {
        if (cloud == null) return;
        isResetting = true;

        MigrateIfNeeded(cloud);
        Data = cloud;
        ReadPreviousExit();
        WriteToDisk(Data);

        if (Data.prisons.Count > 0) TutorialManager.MarkDone();

        if (EconomyManager.Instance != null) EconomyManager.Instance.InitializeEconomy();
        if (OfflineEarningsManager.Instance != null) OfflineEarningsManager.Instance.CancelPending();

        string scene = !string.IsNullOrEmpty(Data.lastPrisonScene) && Application.CanStreamedLevelBeLoaded(Data.lastPrisonScene)
            ? Data.lastPrisonScene
            : FirstPrisonScene;
        SceneManager.LoadScene(scene);
    }

    public void ResetGame()
    {
        isResetting = true;

        if (File.Exists(savePath)) File.Delete(savePath);
        Data = new SaveData();
        PreviousSessionExitUtc = null;

        float music = PlayerPrefs.GetFloat(GameAudioSettings.MusicKey, 1f);
        float sfx = PlayerPrefs.GetFloat(GameAudioSettings.SfxKey, 1f);
        bool hasLanguage = PlayerPrefs.HasKey(LocalizationManager.LanguageKey);
        int language = PlayerPrefs.GetInt(LocalizationManager.LanguageKey, 0);
        int privacy = PlayerPrefs.GetInt(PrivacyConsent.AcceptedVersionKey, 0);
        PlayerPrefs.DeleteAll();
        if (privacy > 0) PlayerPrefs.SetInt(PrivacyConsent.AcceptedVersionKey, privacy);
        TutorialManager.OnProgressReset();
        if (hasLanguage) PlayerPrefs.SetInt(LocalizationManager.LanguageKey, language);
        PlayerPrefs.SetFloat(GameAudioSettings.MusicKey, music);
        PlayerPrefs.SetFloat(GameAudioSettings.SfxKey, sfx);
        TrustedTime.Save();
        PlayerPrefs.Save();

        if (EconomyManager.Instance != null) EconomyManager.Instance.InitializeEconomy();
        if (OfflineEarningsManager.Instance != null) OfflineEarningsManager.Instance.CancelPending();

        Time.timeScale = 1f;
        SceneNavigator.ResetLastPrison();
        SceneManager.LoadScene(FirstPrisonScene);
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus) SaveGame();
    }

    private void OnApplicationQuit()
    {
        SaveGame();
    }

    private SaveData ReadFromDisk()
    {
        if (!File.Exists(savePath)) return null;

        try
        {
            string json = File.ReadAllText(savePath);
            return JsonUtility.FromJson<SaveData>(json);
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveSystem] Не вдалося прочитати збереження: {e.Message}");
            return null;
        }
    }

    private void WriteToDisk(SaveData data)
    {
        try
        {
            string tempPath = savePath + ".tmp";
            File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));
            if (File.Exists(savePath)) File.Delete(savePath);
            File.Move(tempPath, savePath);
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveSystem] Не вдалося записати збереження: {e.Message}");
        }
    }

    private static void MigrateIfNeeded(SaveData data)
    {
        if (data.prisons == null) data.prisons = new System.Collections.Generic.List<PrisonSaveData>();
        if (data.stats == null) data.stats = new System.Collections.Generic.List<StatEntry>();
        if (data.claimedAchievements == null) data.claimedAchievements = new System.Collections.Generic.List<string>();
        if (data.ownedGuards == null) data.ownedGuards = new System.Collections.Generic.List<string>();
        if (data.boosts == null) data.boosts = new System.Collections.Generic.List<BoostSave>();
        if (data.ownedSkins == null) data.ownedSkins = new System.Collections.Generic.List<string>();
        if (data.processedPurchases == null) data.processedPurchases = new System.Collections.Generic.List<string>();
        if (data.redeemedPromoCodes == null) data.redeemedPromoCodes = new System.Collections.Generic.List<string>();
        if (data.dailyQuests == null) data.dailyQuests = new System.Collections.Generic.List<QuestSave>();
        if (data.weeklyQuests == null) data.weeklyQuests = new System.Collections.Generic.List<QuestSave>();
        if (data.prestigeUpgrades == null) data.prestigeUpgrades = new System.Collections.Generic.List<StatEntry>();
        if (data.ownedProducts == null) data.ownedProducts = new System.Collections.Generic.List<string>();

        if (data.prestigeShopVersion < 1)
        {
            data.prestigeShopVersion = 1;
            data.prestigeTokens += data.prestigePoints;
        }

        if (data.workshops != null && data.workshops.Count > 0 && data.GetPrison(FirstPrisonScene) == null)
        {
            data.SetPrison(new PrisonSaveData
            {
                sceneName = FirstPrisonScene,
                workshops = data.workshops
            });
        }
        data.workshops = new System.Collections.Generic.List<WorkshopSaveData>();
    }
}
