using UnityEngine;

/// <summary>
/// Покращення зека. Сама панель — вікно ZekUpgradeWindow у спільному стилі вікон;
/// стара панель у сцені лишається прихованою.
/// </summary>
public class ZekUpgradeUI : MonoBehaviour
{
    public static ZekUpgradeUI Instance { get; private set; }

    /// <summary>База рівнів зеків (з GameBalance; запасний варіант — з інспектора).</summary>
    public static ZekLevelsData Database =>
        GameBalance.Default.zekLevels != null ? GameBalance.Default.zekLevels : Instance != null ? Instance.database : null;

    /// <summary>Чи відкрите зараз вікно покращення зека.</summary>
    public static bool IsOpen => MetaUI.Current is ZekUpgradeWindow;

    [Header("Стара панель сцени (ховається)")]
    public GameObject panelUpgradePrisoners;

    [Header("База даних (запасна, основна — у GameBalance)")]
    public ZekLevelsData database;

    private void Awake()
    {
        Instance = this;
        if (panelUpgradePrisoners != null) panelUpgradePrisoners.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void OpenPanel(ZekWorker zek)
    {
        if (zek == null || Database == null || Database.MaxLevel == 0) return;
        MetaUI.Open(new ZekUpgradeWindow(zek));
    }

    public void ClosePanel()
    {
        if (IsOpen) MetaUI.Close();
    }

    /// <summary>Залишено для старих кнопок у сценах: покращує зека з відкритого вікна.</summary>
    public void BuyUpgrade()
    {
        if (MetaUI.Current is ZekUpgradeWindow window) TryUpgrade(window.Zek);
    }

    public static bool CanUpgrade(ZekWorker zek)
    {
        ZekLevelsData db = Database;
        return zek != null && db != null && zek.level < db.MaxLevel;
    }

    public static double GetUpgradeCost(ZekWorker zek) =>
        CanUpgrade(zek) ? System.Math.Round(Database.levels[zek.level].upgradeCost * PrisonConfigurator.CostMultiplier *
                                             WorkshopManager.IncomeFactorOf(zek.Workshop)) : 0;

    public static bool TryUpgrade(ZekWorker zek)
    {
        if (!CanUpgrade(zek) || EconomyManager.Instance == null) return false;
        if (!EconomyManager.Instance.TrySpendMoney(GetUpgradeCost(zek))) return false;

        zek.SetLevel(zek.level + 1, Database);
        MetaProgress.Add(StatId.ZekUpgrades);
        Feedback.Purchase(zek.transform);
        if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
        return true;
    }
}
