using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Купівля нових конвеєрів (з зеком). Працює для того цеху, на який зараз дивиться гравець:
/// кнопка купівлі сама переїжджає до поточного цеху, а кількість куплених ліній і ціна рахуються для кожного цеху окремо.
/// </summary>
public class ConveyorManager : MonoBehaviour
{
    public static ConveyorManager Instance { get; private set; }

    [Header("Економіка (ціни — у GameBalance)")]
    public TextMeshProUGUI priceText;

    private static int MaxConveyors => Mathf.Max(1, GameBalance.Default.maxConveyorsPerWorkshop);

    [Header("Кнопка розблокування")]
    public GameObject buyButton;

    [Header("Налаштування Спавну")]
    public GameObject conveyorPrefab;
    [Tooltip("Останній конвеєр першого цеху — від нього рахується, де стоїть кнопка купівлі")]
    public Transform lastConveyor;
    [Tooltip("Відстань між лініями конвеєрів. Менше 2.5 — наступна лінія налазить на попередню")]
    public float verticalOffset = 2.5f;

    [Header("Батьківський об'єкт (перший цех)")]
    public Transform parentWorkshop;

    private class WorkshopLines
    {
        public int bought;
        public Transform last; // найнижчий конвеєр цеху — новий ставиться під ним
    }

    private readonly Dictionary<Workshop, WorkshopLines> lines = new Dictionary<Workshop, WorkshopLines>();
    private Vector3 buttonOffset; // положення кнопки відносно останнього конвеєра
    private bool isInitialized;

    private static Workshop CurrentWorkshop => WorkshopManager.Instance != null ? WorkshopManager.Instance.CurrentWorkshop : null;

    /// <summary>Ціна наступного конвеєра в поточному цеху.</summary>
    public double CurrentPrice => GetPrice(CurrentWorkshop);

    private void Awake()
    {
        if (Instance == null || Instance == this) Instance = this;
        else Destroy(this);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnEnable() => LocalizationManager.OnLanguageChanged += Refresh;
    private void OnDisable() => LocalizationManager.OnLanguageChanged -= Refresh;

    private void Start()
    {
        StylePriceText();
        if (buyButton != null)
            AffordableTint.Attach(buyButton.transform, AffordableTint.Money(() => GetPrice(CurrentWorkshop)));
        Refresh();
    }

    // ---------- Стан цехів ----------

    private void EnsureInitialized()
    {
        if (isInitialized) return;
        isInitialized = true;

        // Кнопка в сцені розставлена відносно першого конвеєра першого цеху.
        // Сам конвеєр тепер створюється з префаба, тому беремо його з цеху, а не з посилання в інспекторі.
        Transform reference = null;
        Workshop first = parentWorkshop != null ? parentWorkshop.GetComponent<Workshop>() : null;
        if (first == null && WorkshopManager.Instance != null) first = WorkshopManager.Instance.FirstWorkshop;
        if (first != null && first.conveyors.Count > 0 && first.conveyors[0] != null)
            reference = first.conveyors[0].transform;
        else if (lastConveyor != null)
            reference = lastConveyor;

        if (buyButton != null && reference != null)
            buttonOffset = buyButton.transform.position - reference.position;
    }

    private WorkshopLines GetLines(Workshop workshop)
    {
        EnsureInitialized();
        if (workshop == null) return null;

        if (!lines.TryGetValue(workshop, out WorkshopLines state))
        {
            state = new WorkshopLines();

            // Найнижчий із наявних конвеєрів цеху
            foreach (var conveyor in workshop.conveyors)
            {
                if (conveyor == null) continue;
                if (state.last == null || conveyor.transform.position.y < state.last.position.y)
                    state.last = conveyor.transform;
            }
            lines[workshop] = state;
        }
        return state;
    }

    /// <summary>Скільки конвеєрів куплено в цеху (для збереження).</summary>
    public int GetBought(Workshop workshop)
    {
        WorkshopLines state = GetLines(workshop);
        return state != null ? state.bought : 0;
    }

    public bool CanBuyMore(Workshop workshop)
    {
        WorkshopLines state = GetLines(workshop);
        return state != null && state.last != null && workshop.IsUnlocked && workshop.conveyors.Count < MaxConveyors;
    }

    /// <summary>Ціна наступного конвеєра в указаному цеху (для туторіалу).</summary>
    public double GetPriceFor(Workshop workshop) => GetPrice(workshop);

    private double GetPrice(Workshop workshop)
    {
        // Ціна залежить від в'язниці (її множник цін) і від цеху: у дорожчому цеху конвеєр коштує більше
        // Від цеху ціна росте так само, як дохід цеху (не лінійно від його ціни) — інакше пізні цехи окуповуються гірше
        double workshopFactor = WorkshopManager.IncomeFactorOf(workshop);
        GameBalance balance = GameBalance.Default;
        double price = balance.conveyorBasePrice * Math.Pow(balance.conveyorPriceGrowth, GetBought(workshop)) *
                       PrisonConfigurator.CostMultiplier * workshopFactor;
        return Math.Round(price);
    }

    // ---------- Купівля ----------

    /// <summary>Купує конвеєр у цеху, на який зараз дивиться гравець. Призначено на кнопку.</summary>
    public void BuyNextConveyor()
    {
        Workshop workshop = CurrentWorkshop;
        if (!CanBuyMore(workshop)) return; // цех закритий або досягнуто ліміту

        if (EconomyManager.Instance == null || !EconomyManager.Instance.TrySpendMoney(GetPrice(workshop)))
        {
            Debug.Log("Недостатньо грошей для покупки!");
            return;
        }

        SpawnConveyor(workshop);
        Refresh();

        MetaProgress.Add(StatId.ConveyorsBought);
        GameAnalytics.Event("conveyor_bought",
            ("prison", UnityEngine.SceneManagement.SceneManager.GetActiveScene().name),
            ("workshop", WorkshopManager.Instance != null ? WorkshopManager.Instance.CurrentIndex + 1 : 0),
            ("lines", workshop.conveyors.Count));
        WorkshopLines state = GetLines(workshop);
        Feedback.Purchase(state != null ? state.last : null);

        if (SaveSystem.Instance != null) SaveSystem.Instance.SaveGame();
    }

    /// <summary>Відновлює куплені конвеєри цеху зі збереження (без оплати).</summary>
    public void RestoreBought(Workshop workshop, int count)
    {
        WorkshopLines state = GetLines(workshop);
        if (state == null) return;

        while (state.bought < count && state.last != null && workshop.conveyors.Count < MaxConveyors)
            if (!SpawnConveyor(workshop)) break;

        Refresh();
    }

    private bool SpawnConveyor(Workshop workshop)
    {
        WorkshopLines state = GetLines(workshop);
        if (conveyorPrefab == null || state == null || state.last == null)
        {
            Debug.LogError("[ConveyorManager] Не задано conveyorPrefab або в цеху немає жодного конвеєра");
            return false;
        }

        Vector3 lastPos = state.last.position;
        Vector3 newPos = new Vector3(lastPos.x, lastPos.y - verticalOffset, lastPos.z);
        GameObject newConveyor = Instantiate(conveyorPrefab, newPos, Quaternion.identity, workshop.transform);
        state.last = newConveyor.transform;
        state.bought++;

        Conveyor conveyor = newConveyor.GetComponent<Conveyor>();
        if (conveyor != null) workshop.RegisterConveyor(conveyor);
        LocalizationManager.Localize(newConveyor);
        return true;
    }

    // ---------- Кнопка ----------

    /// <summary>Оновлює кнопку купівлі під поточний цех: положення, ціну, видимість.</summary>
    public void Refresh()
    {
        Workshop workshop = CurrentWorkshop;
        WorkshopLines state = GetLines(workshop);

        // Кнопки немає, якщо цех ще не куплено або в ньому вже максимум конвеєрів
        bool canBuy = CanBuyMore(workshop);
        if (buyButton != null)
        {
            buyButton.SetActive(canBuy);
            if (canBuy) buyButton.transform.position = state.last.position + buttonOffset;
        }

        if (canBuy && priceText != null)
            priceText.text = LocalizationManager.Get("ui_unlock_conveyor", NumberFormatter.Format(GetPrice(workshop)));
    }

    // Оформлення напису на кнопці: жирний, темно-коричневий під нову бежеву кнопку, сам підлаштовує розмір
    private void StylePriceText()
    {
        if (priceText == null) return;

        priceText.richText = true;
        priceText.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
        priceText.color = new Color(0.29f, 0.18f, 0.09f);
        priceText.alignment = TextAlignmentOptions.Center;
        priceText.characterSpacing = 4f;
        priceText.lineSpacing = -10f;
        priceText.textWrappingMode = TextWrappingModes.NoWrap;
        priceText.margin = new Vector4(18f, 14f, 18f, 14f);
        priceText.fontSizeMax = 44f;
        priceText.fontSizeMin = 10f;
        priceText.enableAutoSizing = true;
    }
}
