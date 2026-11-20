using System;
using UnityEngine;

public enum GuardRarity { Common, Uncommon, Rare, Epic, Legendary }

public enum StatId
{
    ConveyorsBought,
    GuardsHired,
    ZekUpgrades,
    GuardUpgrades,
    WorkshopsBought,
    PrisonsBought,
    MoneyEarned,
    Escapes,
    Prestiges,
    AdsWatched,
    DailyClaims,
    BoostsUsed,
    CardsBought,
    PlaySeconds,
    MaxIncomePerSecond,
    Experience
}

public enum BoostType { Income, ZekSpeed, NoEscapes }

[Serializable]
public class PrisonBalance
{
    public string sceneName;
    public float incomeMultiplier = 1f;
    public float costMultiplier = 1f;
    [Range(0f, 1f)] public float baseEscapeChance = 0.2f;
    public double[] workshopCosts = { 500, 1000, 5000, 50000 };
    public int[] workshopLevels = Array.Empty<int>();

    public int GetRequiredLevel(int workshopIndex) =>
        workshopLevels != null && workshopIndex >= 0 && workshopIndex < workshopLevels.Length
            ? Mathf.Max(1, workshopLevels[workshopIndex]) : 1;
}

[Serializable]
public class AchievementDef
{
    public string id;
    public StatId stat;
    public double target = 1;
    public int gems = 5;
}

[Serializable]
public class BoostDef
{
    public string id;
    public BoostType type;
    public float multiplier = 2f;
    public float durationSeconds = 120f;
    public int gemCost = 5;
    public bool allowAd = true;
}

/// <summary>
/// Уся економіка гри в одному місці: ціни, множники, нагороди, досягнення, бусти, картки охоронців.
/// Файл лежить у Assets/Resources/GameBalance.asset — гра завантажує його сама.
/// </summary>
[CreateAssetMenu(fileName = "GameBalance", menuName = "Tycoon/Game Balance")]
public class GameBalance : ScriptableObject
{
    private const string RESOURCE = "GameBalance";

    [Header("Start")]
    public double startingMoney = 0;
    public int startingGems = 10;

    [Header("Conveyors")]
    public double conveyorBasePrice = 50;
    public double conveyorPriceGrowth = 1.5;
    public int maxConveyorsPerWorkshop = 5;
    [Tooltip("Скільки коштує одне дерево в найдешевшому цеху")]
    public double woodPrice = 4;
    [Tooltip("Наскільки дорожчий цех платить більше за дерево: 1 — пропорційно ціні цеху (цех у 100 разів дорожчий платить ×100), 0.75 — ×31, 0.5 — ×10")]
    [Range(0f, 1f)] public double workshopIncomeExponent = 0.75;

    [Header("Guards")]
    public double guardHireCostGrowth = 1.5;

    [Header("Zeks")]
    public ZekLevelsData zekLevels;
    [Tooltip("Як часто (секунд) для кожного зека перевіряється шанс втечі. Шанс з охоронця / в'язниці — на одну перевірку")]
    public float escapeCheckInterval = 30f;
    public float escapeRunSpeedMultiplier = 1.2f;
    public float escapeReturnDelay = 3f;
    [Tooltip("Скільки разів треба швидко натиснути «Лови!», щоб спіймати утікача")]
    public int catchTapsRequired = 7;
    [Tooltip("Наскільки швидко спадає прогрес «Лови!», якщо не натискати (частка за секунду)")]
    public float catchProgressDecay = 0.6f;
    [Tooltip("Як часто (секунд) можна пропонувати повернути втікача за рекламу")]
    public float escapeOfferCooldown = 0f;
    [Tooltip("Ціна повернення втікача в кристалах за кожен втрачений рівень")]
    public int escapeReturnGemsPerLevel = 2;

    [Header("Player Levels")]
    public int maxPlayerLevel = 100;
    [Tooltip("Скільки досвіду треба на перший рівень")]
    public double levelBaseXp = 200;
    [Tooltip("У скільки разів кожен наступний рівень дорожчий за попередній")]
    public double levelXpGrowth = 1.28;
    public int levelUpGems = 2;
    [Tooltip("Досвід за одне здане дерево (можна дробове, наприклад 0.6)")]
    public float xpPerWood = 0.6f;
    [Tooltip("Надбавка до досвіду за дерево за кожен наступний цех (0.1 = +10%)")]
    public float xpWoodWorkshopBonus = 0.1f;
    [Tooltip("Надбавка до досвіду за дерево за кожну наступну в'язницю (0.25 = +25%)")]
    public float xpWoodPrisonBonus = 0.25f;
    public int xpConveyorBought = 10;
    public int xpZekUpgrade = 5;
    public int xpGuardHired = 20;
    public int xpGuardUpgrade = 10;
    public int xpWorkshopBought = 50;
    public int xpPrisonBought = 150;
    public int xpZekCaught = 15;
    public int xpAchievement = 25;
    public int xpDailyClaim = 10;

    [Header("Prisons")]
    public PrisonBalance[] prisons = Array.Empty<PrisonBalance>();

    [Header("Offline Earnings")]
    public float maxOfflineHours = 2f;
    public float offlineEarningsMultiplier = 0.5f;
    public float minSecondsAway = 30f;
    public int offlineDoubleGemsCost = 10;

    [Header("Prestige")]
    public double prestigeBaseEarnings = 1000000;
    public double prestigeExponent = 0.5;
    public float prestigeBonusPerPoint = 0.1f;

    [Header("Daily Reward (gems per day of the streak)")]
    public int[] dailyGems = { 2, 3, 5, 5, 8, 10, 20 };

    [Header("Boosts")]
    public BoostDef[] boosts = Array.Empty<BoostDef>();

    [Header("Achievements")]
    public AchievementDef[] achievements = Array.Empty<AchievementDef>();

    [Header("Guards (cards)")]
    public GuardDataSO[] starterGuards = Array.Empty<GuardDataSO>();
    public GuardDataSO[] guardCards = Array.Empty<GuardDataSO>();

    [Header("Anti-cheat time")]
    public string timeServerUrl = "https://www.google.com";

    [Header("Privacy")]
    [Tooltip("Публічне посилання на політику конфіденційності (те саме, що в Google Play Console)")]
    public string privacyPolicyUrl;
    [Tooltip("Збільште, коли змінюєте політику, — гравці побачать вікно згоди ще раз")]
    public int privacyPolicyVersion = 1;

    private static GameBalance cached;

    public static GameBalance Default
    {
        get
        {
            if (cached == null)
            {
                cached = Resources.Load<GameBalance>(RESOURCE);
                if (cached == null) cached = CreateInstance<GameBalance>();
            }
            return cached;
        }
    }

    private static readonly PrisonBalance fallbackPrison = new PrisonBalance();

    public PrisonBalance GetPrison(string sceneName)
    {
        if (prisons != null)
            foreach (var prison in prisons)
                if (prison != null && prison.sceneName == sceneName) return prison;
        return fallbackPrison;
    }

    public BoostDef GetBoost(string id)
    {
        if (boosts != null)
            foreach (var boost in boosts)
                if (boost != null && boost.id == id) return boost;
        return null;
    }

    public GuardDataSO FindGuard(string assetName)
    {
        if (string.IsNullOrEmpty(assetName)) return null;
        foreach (var guard in starterGuards) if (guard != null && guard.name == assetName) return guard;
        foreach (var guard in guardCards) if (guard != null && guard.name == assetName) return guard;
        return null;
    }
}
