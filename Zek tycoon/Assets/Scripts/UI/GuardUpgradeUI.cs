using UnityEngine;

/// <summary>
/// Покращення та звільнення охоронця. Сама панель — вікно GuardUpgradeWindow у спільному стилі вікон;
/// стара панель у сцені лишається прихованою.
/// </summary>
public class GuardUpgradeUI : MonoBehaviour
{
    public static GuardUpgradeUI Instance { get; private set; }

    [Header("Стара панель сцени (ховається)")]
    [SerializeField] private GameObject panelObject;

    private void Awake()
    {
        if (Instance == null || Instance == this) Instance = this;
        else { Destroy(this); return; }

        if (panelObject != null) panelObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void ShowPanel(GuardController guard)
    {
        if (guard == null || guard.Data == null) return;
        MetaUI.Open(new GuardUpgradeWindow(guard));
    }

    public void HidePanel()
    {
        if (MetaUI.Current is GuardUpgradeWindow) MetaUI.Close();
    }

    public static double GetUpgradeCost(GuardController guard) =>
        guard != null && guard.CanUpgrade ? System.Math.Round(guard.NextLevel.upgradeCost * PrisonConfigurator.CostMultiplier *
                                                     WorkshopManager.IncomeFactorOf(guard.GetComponentInParent<Workshop>())) : 0;

    public static bool TryUpgrade(GuardController guard)
    {
        if (guard == null || !guard.CanUpgrade || EconomyManager.Instance == null) return false;
        if (!EconomyManager.Instance.TrySpendMoney(GetUpgradeCost(guard))) return false;

        guard.Upgrade();
        MetaProgress.Add(StatId.GuardUpgrades);
        Feedback.Purchase(guard.transform);
        if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
        return true;
    }

    public static void Fire(GuardController guard)
    {
        if (guard == null) return;

        Workshop workshop = guard.GetComponentInParent<Workshop>();
        if (workshop == null) return;

        workshop.RemoveGuard();
        if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
        if (WorkshopManager.Instance != null) WorkshopManager.Instance.RefreshGuardSlots();
    }
}
