using System;
using System.Collections.Generic;

[Serializable]
public class ConveyorSaveData
{
    public int conveyorIndex;
    public int zekLevel = 1;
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

    public string lastDailyClaimDate;
    public int dailyStreak;

    public List<string> ownedSkins = new List<string>();
    public string equippedSkin;
    public string equippedGuardSkin;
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
