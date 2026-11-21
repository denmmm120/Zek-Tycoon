using System;
using System.Collections.Generic;

[Serializable]
public class ConveyorSaveData
{
    public int conveyorIndex;
    public int zekLevel = 1;
    /// <summary>Риса характеру зека (назва файлу ZekTraitSO). Порожньо в старих збереженнях — зек отримає випадкову.</summary>
    public string traitId;
}

[Serializable]
public class WorkshopSaveData
{
    public int workshopIndex;
    public bool isUnlocked;
    /// <summary>Скільки конвеєрів докуплено в цьому цеху.</summary>
    public int boughtConveyors;
    public List<ConveyorSaveData> conveyors = new List<ConveyorSaveData>();

    public bool hasGuard;
    public int guardLevel;
    public string guardId;
}

/// <summary>Стан однієї в'язниці (однієї сцени). Кожна в'язниця зберігається окремо.</summary>
[Serializable]
public class PrisonSaveData
{
    public string sceneName;
    /// <summary>Старий формат: куплені конвеєри першого цеху. Тепер зберігається в кожному цеху окремо.</summary>
    public int boughtConveyors;
    /// <summary>Скільки грошей на секунду приносять автоматизовані (з охоронцем) цехи цієї в'язниці.</summary>
    public double automatedIncomePerSecond;
    /// <summary>Коли гравець востаннє був у цій в'язниці (UTC). Від цього часу в ній накопичується дохід.</summary>
    public string lastVisitTime;
    public List<WorkshopSaveData> workshops = new List<WorkshopSaveData>();
}

[Serializable]
public class StatEntry
{
    public string id;
    public double value;
}

[Serializable]
public class BoostSave
{
    public string id;
    public long endTicks;
}

/// <summary>Видане завдання: мета та значення статистики на момент видачі (прогрес = зараз − baseline).</summary>
[Serializable]
public class QuestSave
{
    public string id;
    public double baseline;
    public double target;
    public bool claimed;
}

[Serializable]
public class SaveData
{
    public const int CurrentVersion = 3;

    public int version = CurrentVersion;
    public double money;
    public int gems;
    public int totalPrisoners;
    public string lastExitTime;
    /// <summary>Мітка часу збереження (захищений час, ticks) — за нею хмара вирішує, яке збереження новіше.</summary>
    public long saveStamp;
    /// <summary>В'язниця, в якій гравець був востаннє — з неї гра відкривається наступного разу.</summary>
    public string lastPrisonScene;
    public List<PrisonSaveData> prisons = new List<PrisonSaveData>();

    public List<StatEntry> stats = new List<StatEntry>();
    public List<string> claimedAchievements = new List<string>();
    public List<string> ownedGuards = new List<string>();
    public List<BoostSave> boosts = new List<BoostSave>();

    public int prestigePoints;
    public double earnedSincePrestige;

    /// <summary>Знаки престижу — валюта магазину престижу. Не скидаються престижем.</summary>
    public int prestigeTokens;
    /// <summary>Рівні покращень магазину престижу (id → рівень).</summary>
    public List<StatEntry> prestigeUpgrades = new List<StatEntry>();
    /// <summary>1 — гравці, що мали престиж до появи магазину, уже отримали знаки за свої очки.</summary>
    public int prestigeShopVersion;

    /// <summary>Куплені назавжди товари (без реклами, дохід x2, стартовий набір).</summary>
    public List<string> ownedProducts = new List<string>();
    /// <summary>Картка кристалів: до якого моменту діє (UTC ticks) і коли востаннє забрано кристали (yyyy-MM-dd).</summary>
    public long gemCardEndTicks;
    public string gemCardLastClaim;
    /// <summary>Коли почалась обмежена пропозиція стартового набору (UTC ticks, 0 — ще ні).</summary>
    public long starterOfferStartTicks;
    public int starterPopupShows;

    public string lastDailyClaimDate;
    public int dailyStreak;

    /// <summary>День (yyyy-MM-dd) і тиждень (понеділок, yyyy-MM-dd), на які видано завдання.</summary>
    public string questDayKey;
    public string questWeekKey;
    public List<QuestSave> dailyQuests = new List<QuestSave>();
    public List<QuestSave> weeklyQuests = new List<QuestSave>();
    public bool dailyQuestBonusClaimed;
    public bool weeklyQuestBonusClaimed;

    public List<string> ownedSkins = new List<string>();
    public string equippedSkin;
    public string equippedGuardSkin;
    /// <summary>Колесо фортуни: коли було останнє безкоштовне обертання (ticks UTC) і скільки обертань усього.</summary>
    public long wheelLastFreeTicks;
    public int wheelSpins;
    /// <summary>Виграш, який ще не видано (гру закрили, поки колесо крутилося). -1 — немає.</summary>
    public int wheelPendingPrize = -1;
    /// <summary>Уже використані промокоди (у нижньому регістрі).</summary>
    public List<string> redeemedPromoCodes = new List<string>();
    /// <summary>Оброблені покупки (ID транзакцій) — щоб повторна доставка не видала нагороду двічі.</summary>
    public List<string> processedPurchases = new List<string>();

    /// <summary>Старий формат (v1): цехи без прив'язки до в'язниці. Читається лише для міграції.</summary>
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
