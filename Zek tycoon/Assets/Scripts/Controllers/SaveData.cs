using System;
using System.Collections.Generic;

/// <summary>Збережена лінія цеху: номер конвеєра, рівень і риса характеру зека.</summary>
[Serializable]
public class ConveyorSaveData
{
    public int conveyorIndex;
    public int zekLevel = 1;
    public string traitId;
}

/// <summary>Збережений цех: чи куплено, скільки докуплено ліній, зеки на лініях і найнятий охоронець.</summary>
[Serializable]
public class WorkshopSaveData
{
    public int workshopIndex;
    public bool isUnlocked;
    public int boughtConveyors;
    public List<ConveyorSaveData> conveyors = new List<ConveyorSaveData>();

    public bool hasGuard;
    public int guardLevel;
    public string guardId;
}

/// <summary>
/// Збережена в'язниця (одна сцена): її цехи, автоматичний дохід за секунду і час останнього візиту —
/// з них рахується, скільки в'язниця заробила, поки гравець був деінде.
/// </summary>
[Serializable]
public class PrisonSaveData
{
    public string sceneName;
    public int boughtConveyors;
    public double automatedIncomePerSecond;
    public string lastVisitTime;
    public List<WorkshopSaveData> workshops = new List<WorkshopSaveData>();
}

/// <summary>Пара «назва → число»: статистика гравця (StatId) і рівні покращень магазину престижу.</summary>
[Serializable]
public class StatEntry
{
    public string id;
    public double value;
}

/// <summary>Активний буст: його id і момент закінчення (UTC ticks).</summary>
[Serializable]
public class BoostSave
{
    public string id;
    public long endTicks;
}

/// <summary>Видане щоденне / тижневе завдання: мета і значення статистики на момент видачі (прогрес = зараз − baseline).</summary>
[Serializable]
public class QuestSave
{
    public string id;
    public double baseline;
    public double target;
    public bool claimed;
}

/// <summary>
/// Увесь прогрес гравця — саме цей об'єкт SaveSystem пише в savegame.json (JsonUtility) і в хмару.
/// Містить: гроші, кристали, в'язниці (PrisonSaveData), статистику й досягнення, бусти, картки охоронців,
/// престиж і магазин престижу, покупки й спецпропозиції, щоденну нагороду, завдання, скіни, колесо фортуни,
/// промокоди й оброблені покупки. Логіки тут немає — лише дані.
/// Нові поля додавайте зі значенням за замовчуванням і за потреби доповнюйте SaveSystem.MigrateIfNeeded.
/// Список workshops — старий формат (v1), читається лише для міграції.
/// </summary>
[Serializable]
public class SaveData
{
    public const int CurrentVersion = 3;

    public int version = CurrentVersion;
    public double money;
    public int gems;
    public int totalPrisoners;
    public string lastExitTime;
    public long saveStamp;
    public string lastPrisonScene;
    public List<PrisonSaveData> prisons = new List<PrisonSaveData>();

    public List<StatEntry> stats = new List<StatEntry>();
    public List<string> claimedAchievements = new List<string>();
    public List<string> ownedGuards = new List<string>();
    public List<BoostSave> boosts = new List<BoostSave>();

    public int prestigePoints;
    public double earnedSincePrestige;

    public int prestigeTokens;
    public List<StatEntry> prestigeUpgrades = new List<StatEntry>();
    public int prestigeShopVersion;

    public List<string> ownedProducts = new List<string>();
    public long gemCardEndTicks;
    public string gemCardLastClaim;
    public long starterOfferStartTicks;
    public int starterPopupShows;

    public string lastDailyClaimDate;
    public int dailyStreak;

    public string questDayKey;
    public string questWeekKey;
    public List<QuestSave> dailyQuests = new List<QuestSave>();
    public List<QuestSave> weeklyQuests = new List<QuestSave>();
    public bool dailyQuestBonusClaimed;
    public bool weeklyQuestBonusClaimed;

    public List<string> ownedSkins = new List<string>();
    public string equippedSkin;
    public string equippedGuardSkin;
    public long wheelLastFreeTicks;
    public int wheelSpins;
    public int wheelPendingPrize = -1;
    public List<string> redeemedPromoCodes = new List<string>();
    public List<string> processedPurchases = new List<string>();

    public List<WorkshopSaveData> workshops = new List<WorkshopSaveData>();

    public PrisonSaveData GetPrison(string sceneName)
    {
        return prisons.Find(p => p.sceneName == sceneName);
    }

    public void SetPrison(PrisonSaveData prison)
    {
        int index = prisons.FindIndex(p => p.sceneName == prison.sceneName);
        if (index >= 0) prisons[index] = prison;
        else prisons.Add(prison);
    }

    public double GetTotalAutomatedIncome()
    {
        double total = 0;
        foreach (var p in prisons) total += p.automatedIncomePerSecond;
        return total;
    }
}
