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
    Experience,
    // Нові статистики дописуються лише в кінець: досягнення й завдання зберігають номер статистики
    ZeksCaught,
    ResourcesDelivered,
    EventsCompleted,
    QuestsCompleted
}

public enum BoostType { Income, ZekSpeed, NoEscapes }

public enum QuestPeriod { Daily, Weekly }

/// <summary>Що дає покращення з магазину престижу (за кожен рівень — Value Per Level).</summary>
public enum PrestigeUpgradeType
{
    /// <summary>Дохід: +частка (0.1 = +10%).</summary>
    Income,
    /// <summary>Офлайн-дохід: +години до ліміту.</summary>
    OfflineHours,
    /// <summary>Офлайн-дохід: +частка до множника (0.1 = +10 відсоткових пунктів).</summary>
    OfflineRate,
    /// <summary>Стартові гроші після престижу.</summary>
    StartMoney,
    /// <summary>Шанс утечі: −частка (0.08 = −8%).</summary>
    EscapeReduction,
    /// <summary>Швидкість роботи зеків: +частка.</summary>
    ZekSpeed,
    /// <summary>Нові зеки приходять на стільки рівнів вище.</summary>
    NewcomerLevel,
    /// <summary>«Лови!»: на стільки натискань менше.</summary>
    CatchTaps
}

/// <summary>Постійне покращення з магазину престижу. Ключі тексту: pshop_{id}, pshop_{id}_desc.</summary>
[Serializable]
public class PrestigeUpgradeDef
{
    public string id;
    public PrestigeUpgradeType type;
    [Min(1)] public int maxLevel = 5;
    [Tooltip("Ціна першого рівня в знаках престижу")]
    [Min(1)] public int baseCost = 1;
    [Tooltip("У скільки разів дорожчає кожен наступний рівень")]
    [Min(1f)] public float costGrowth = 1.5f;
    public float valuePerLevel = 0.1f;
}

/// <summary>Щоденне або тижневе завдання: зробити щось певну кількість разів за період.</summary>
[Serializable]
public class QuestDef
{
    public string id;
    public StatId stat;
    [Tooltip("Скільки разів треба зробити (найменша мета)")]
    public double target = 1;
    [Tooltip("Надбавка до мети за кожен рівень гравця — щоб завдання не ставали надто легкими")]
    public double targetPerPlayerLevel = 0;
    [Tooltip("Лише для заробітку грошей: мета = дохід за секунду × стільки секунд (але не менше Target)")]
    public float incomeSeconds = 0;
    public int gems = 3;
    public int xp = 20;
    [Min(0f)] public float weight = 1f;
    public int minPlayerLevel = 1;
}

public enum RandomEventType
{
    /// <summary>Перевірка: якщо за час події ніхто не втече — нагорода.</summary>
    Inspection,
    /// <summary>Контрабанда: на екрані з'являється пакунок, який треба встигнути забрати.</summary>
    Contraband,
    /// <summary>Бунт: зеки тікають частіше, поки гравець його не придушить.</summary>
    Riot,
    /// <summary>Термінове замовлення: дохід помножено на якийсь час.</summary>
    RushOrder,
    /// <summary>Підкоп: один із зеків тікає просто зараз — його можна спіймати.</summary>
    Tunnel
}

/// <summary>Випадкова подія у в'язниці. Ключі тексту: event_{id}_title, event_{id}_desc.</summary>
[Serializable]
public class RandomEventDef
{
    public string id;
    public RandomEventType type;
    [Min(0f)] public float weight = 1f;
    [Tooltip("Скільки секунд триває подія")]
    public float durationSeconds = 60f;
    [Tooltip("Множник: дохід (RushOrder) або шанс втечі (Riot)")]
    public float multiplier = 2f;
    [Tooltip("Скільки разів треба натиснути, щоб придушити бунт")]
    public int tapsRequired = 15;
    public int rewardGems = 0;
    [Tooltip("Гроші в нагороду = дохід за секунду × стільки секунд")]
    public float rewardIncomeSeconds = 0f;
    [Tooltip("Найменша нагорода грошима (на початку гри дохід ще малий)")]
    public double rewardMinMoney = 0;
    public int minPlayerLevel = 1;
}

public enum WheelPrizeType
{
    /// <summary>Гроші: Amount — скільки годин поточного доходу.</summary>
    Coins,
    /// <summary>Кристали: Amount — кількість.</summary>
    Gems,
    /// <summary>Безкоштовний буст: Boost Id з розділу Boosts.</summary>
    Boost,
    /// <summary>Випадковий скін, якого ще немає (якщо всі є — Fallback Gems кристалів).</summary>
    Skin,
    /// <summary>Досвід: Amount — частка досвіду, потрібного до наступного рівня (0.3 = 30%).</summary>
    Xp
}

/// <summary>Сектор колеса фортуни. Ключ підпису: wheel_prize_{id}.</summary>
[Serializable]
public class WheelPrizeDef
{
    public string id;
    public WheelPrizeType type;
    [Tooltip("Coins — сума на старті ($, далі росте з доходом — див. wheelCoinsBaseIncome), Gems — кристалів, Xp — частка рівня")]
    public float amount = 1f;
    [Tooltip("Для Boost: ID бусту")]
    public string boostId;
    [Tooltip("Для Skin: скільки кристалів дати, якщо всі скіни вже є")]
    public int fallbackGems = 30;
    [Tooltip("Шанс випадіння відносно інших секторів (показується гравцю у відсотках)")]
    [Min(0f)] public float weight = 1f;
    public Color color = Color.white;
}

[Serializable]
public class PrisonBalance
{
    public string sceneName;
    [Tooltip("Що добувають зеки в цій в'язниці (назва, кольори, необов'язкові спрайти)")]
    public PrisonResourceSO resource;
    [Tooltip("Дохід в'язниці. Щоб нова в'язниця не була кроком назад, тримайте співвідношення ціни/дохід помірним (2–8)")]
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
/// <summary>
/// Промо-режим для зйомки реклами: усе прискорено (див. розділ Promo Video Mode у GameBalance.asset).
/// Коли promoMode вимкнено, усі множники дорівнюють 1 і гра працює як завжди.
/// </summary>
public static class PromoMode
{
    public static bool Enabled => GameBalance.Default.promoMode;
    public static double IncomeMultiplier => Enabled ? Math.Max(1f, GameBalance.Default.promoIncomeMultiplier) : 1.0;
    public static float ZekSpeedMultiplier => Enabled ? Mathf.Max(1f, GameBalance.Default.promoZekSpeedMultiplier) : 1f;
    public static double XpMultiplier => Enabled ? Math.Max(1f, GameBalance.Default.promoXpMultiplier) : 1.0;
}

[CreateAssetMenu(fileName = "GameBalance", menuName = "Tycoon/Game Balance")]
public class GameBalance : ScriptableObject
{
    private const string RESOURCE = "GameBalance";

    [Header("Promo Video Mode (ЛИШЕ ДЛЯ ЗЙОМКИ РЕКЛАМИ — перед релізом вимкнути!)")]
    [Tooltip("Прискорена гра для запису промо-відео: швидкий дохід, досвід, втечі й події")]
    public bool promoMode = false;
    [Tooltip("У скільки разів більше грошей (і живий, і фоновий дохід)")]
    [Min(1f)] public float promoIncomeMultiplier = 30f;
    [Tooltip("У скільки разів швидше працюють зеки (ходьба, рубка, розвантаження)")]
    [Min(1f)] public float promoZekSpeedMultiplier = 2f;
    [Tooltip("У скільки разів більше досвіду — рівні й нові вкладки відкриваються швидко")]
    [Min(1f)] public float promoXpMultiplier = 15f;
    [Tooltip("Як часто зек може втекти (секунд між перевірками)")]
    [Min(1f)] public float promoEscapeCheckInterval = 5f;
    [Tooltip("Найменший шанс утечі на одну перевірку (щоб «Лови!» точно з'явилось у кадрі)")]
    [Range(0f, 1f)] public float promoMinEscapeChance = 0.5f;
    [Tooltip("Пауза між випадковими подіями (секунд)")]
    [Min(1f)] public float promoEventInterval = 8f;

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
    [Tooltip("Скільки рівнів втрачає зек після втечі (на його місце приходить новачок трохи нижчого рівня). 0 — скидання до 1-го рівня")]
    [Min(0)] public int escapeLevelLoss = 2;

    [Header("Zek Traits")]
    [Tooltip("Риси характеру зеків. Кожен новий зек отримує випадкову рису за її вагою")]
    public ZekTraitSO[] zekTraits = Array.Empty<ZekTraitSO>();
    [Tooltip("Ціна зміни риси зека в кристалах")]
    public int traitRerollGems = 15;

    [Header("Player Levels")]
    public int maxPlayerLevel = 100;
    [Tooltip("Скільки досвіду треба на перший рівень")]
    public double levelBaseXp = 200;
    [Tooltip("У скільки разів кожен наступний рівень дорожчий за попередній")]
    public double levelXpGrowth = 1.2;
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
    public double prestigeBaseEarnings = 200000000;
    public double prestigeExponent = 0.5;
    public float prestigeBonusPerPoint = 0.1f;
    [Tooltip("Скільки знаків престижу (валюта магазину престижу) дає кожне очко престижу")]
    public float prestigeTokensPerPoint = 1f;
    public PrestigeUpgradeDef[] prestigeUpgrades = Array.Empty<PrestigeUpgradeDef>();

    [Header("Daily Reward (gems per day of the streak)")]
    public int[] dailyGems = { 2, 3, 5, 5, 8, 10, 20 };

    [Header("Boosts")]
    public BoostDef[] boosts = Array.Empty<BoostDef>();

    [Header("Achievements")]
    public AchievementDef[] achievements = Array.Empty<AchievementDef>();

    [Header("Quests")]
    public QuestDef[] dailyQuests = Array.Empty<QuestDef>();
    public QuestDef[] weeklyQuests = Array.Empty<QuestDef>();
    [Min(1)] public int dailyQuestCount = 3;
    [Min(1)] public int weeklyQuestCount = 3;
    [Tooltip("Додаткові кристали, коли виконано всі щоденні завдання")]
    public int dailyAllBonusGems = 5;
    [Tooltip("Додаткові кристали, коли виконано всі тижневі завдання")]
    public int weeklyAllBonusGems = 25;

    [Header("Fortune Wheel")]
    [Tooltip("Ціна одного обертання в кристалах")]
    public int wheelSpinGems = 10;
    [Tooltip("Раз на скільки годин дається безкоштовне обертання")]
    public float wheelFreeSpinHours = 24f;
    [Tooltip("З якого рівня гравця з'являється колесо")]
    public int wheelMinPlayerLevel = 3;
    [Tooltip("Грошовий сектор дає свою суму (amount, напр. $500), поки дохід не більший за це число $/с; " +
             "далі сума росте пропорційно доходу: amount × дохід / це число")]
    public double wheelCoinsBaseIncome = 20;
    public WheelPrizeDef[] wheelPrizes = Array.Empty<WheelPrizeDef>();

    [Header("Tutorial Unlocks")]
    [Tooltip("Скільки грошей треба назбирати, щоб з'явились стрілки між цехами (і крок туторіалу про новий цех)")]
    public double tutorialArrowsMoney = 1000;
    [Tooltip("З якого рівня гравця на нижній панелі з'являється «Персонажі» (охоронці й скіни)")]
    public int unlockCharactersLevel = 3;
    [Tooltip("З якого рівня з'являється «Магазин»")]
    public int unlockShopLevel = 4;
    [Tooltip("З якого рівня з'являються «Бусти»")]
    public int unlockBoostsLevel = 5;
    [Tooltip("З якого рівня з'являється «Престиж»")]
    public int unlockPrestigeLevel = 8;

    [Header("Random Events")]
    public RandomEventDef[] randomEvents = Array.Empty<RandomEventDef>();
    [Tooltip("Найменша пауза між подіями (секунд)")]
    public float eventMinInterval = 180f;
    [Tooltip("Найбільша пауза між подіями (секунд)")]
    public float eventMaxInterval = 360f;
    [Tooltip("З якого рівня гравця починаються події")]
    public int eventMinPlayerLevel = 2;

    [Header("Guards (cards)")]
    public GuardDataSO[] starterGuards = Array.Empty<GuardDataSO>();
    public GuardDataSO[] guardCards = Array.Empty<GuardDataSO>();

    [Header("Remote balance (без оновлення гри)")]
    [Tooltip("Посилання на balance.json (наприклад, на GitHub Pages). Гра завантажує його при запуску й накладає числа поверх цих. Порожньо — вимкнено")]
    public string remoteBalanceUrl;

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
                GameBalance asset = Resources.Load<GameBalance>(RESOURCE);
                // Під час гри працюємо з копією: віддалені зміни балансу не мають потрапити у файл проєкту
                if (asset != null && Application.isPlaying)
                {
                    cached = Instantiate(asset);
                    cached.name = asset.name;
                    RemoteBalance.ApplyCached(cached);
                }
                else cached = asset;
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

    public ZekTraitSO FindTrait(string assetName)
    {
        if (string.IsNullOrEmpty(assetName) || zekTraits == null) return null;
        foreach (var trait in zekTraits) if (trait != null && trait.name == assetName) return trait;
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
