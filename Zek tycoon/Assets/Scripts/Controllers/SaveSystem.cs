using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Зберігає прогрес у JSON-файл.
/// Дані тримаються в пам'яті (Data) і пишуться на диск:
///  - одразу після важливих дій (SaveGame),
///  - раз на autosaveInterval секунд, якщо щось змінилось (MarkDirty),
///  - при згортанні та закритті гри.
/// </summary>
public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }

    public const string FirstPrisonScene = "Prison_1";
    /// <summary>Сцена-завантажувач із глобальними менеджерами (перша в Build Settings).</summary>
    public const string BootScene = "Boot";
    private const string SAVE_FILE = "savegame.json";

    [SerializeField] private float autosaveInterval = 5f;

    public SaveData Data { get; private set; }

    /// <summary>Коли гравець востаннє був у грі до цього запуску (для офлайн-доходу). null — перший запуск.</summary>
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

    /// <summary>Позначити, що дані змінились — збереження відбудеться під час найближчого автозбереження.</summary>
    public void MarkDirty()
    {
        isDirty = true;
    }

    /// <summary>Повертає збережені дані (з пам'яті, без читання диска).</summary>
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

        // Стан в'язниці оновлюємо лише коли ми в ній. На карті дані в'язниць не чіпаємо.
        if (WorkshopManager.Instance != null)
        {
            PrisonSaveData prison = WorkshopManager.Instance.GetPrisonSaveData();
            if (prison != null)
            {
                Data.SetPrison(prison);
                Data.lastPrisonScene = prison.sceneName; // на карті не змінюється — запам'ятовуємо саме в'язницю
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

    /// <summary>
    /// Престиж: в'язниці й гроші скидаються, а кристали, картки, досягнення, статистика й очки престижу лишаються.
    /// Гра відкривається з першої в'язниці, туторіал повторно не показується.
    /// </summary>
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

    /// <summary>Хмарна копія новіша за локальну: підміняємо дані й перезавантажуємо гру з потрібної в'язниці.</summary>
    public void ApplyCloudSave(SaveData cloud)
    {
        if (cloud == null) return;
        isResetting = true;

        MigrateIfNeeded(cloud);
        Data = cloud;
        ReadPreviousExit();
        WriteToDisk(Data);

        // Прогрес відновлено з хмари (наприклад, після перевстановлення) — туторіал гравцю вже не потрібен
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

        // Скидаємо PlayerPrefs, але залишаємо налаштування звуку та мову
        float music = PlayerPrefs.GetFloat(GameAudioSettings.MusicKey, 1f);
        float sfx = PlayerPrefs.GetFloat(GameAudioSettings.SfxKey, 1f);
        bool hasLanguage = PlayerPrefs.HasKey(LocalizationManager.LanguageKey);
        int language = PlayerPrefs.GetInt(LocalizationManager.LanguageKey, 0);
        int privacy = PlayerPrefs.GetInt(PrivacyConsent.AcceptedVersionKey, 0);
        PlayerPrefs.DeleteAll();
        if (privacy > 0) PlayerPrefs.SetInt(PrivacyConsent.AcceptedVersionKey, privacy); // згоду повторно не питаємо
        TutorialManager.OnProgressReset();
        if (hasLanguage) PlayerPrefs.SetInt(LocalizationManager.LanguageKey, language);
        PlayerPrefs.SetFloat(GameAudioSettings.MusicKey, music);
        PlayerPrefs.SetFloat(GameAudioSettings.SfxKey, sfx);
        TrustedTime.Save(); // захищений час переживає скидання прогресу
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

    // ---------- Диск ----------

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
            // Пишемо у тимчасовий файл і підміняємо — так файл не зіпсується, якщо гра закриється посеред запису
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

        // Магазин престижу з'явився пізніше: гравці з престижем отримують знаки за вже зароблені очки
        if (data.prestigeShopVersion < 1)
        {
            data.prestigeShopVersion = 1;
            data.prestigeTokens += data.prestigePoints;
        }

        // v1: усі цехи лежали в одному списку і належали першій в'язниці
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
