using System;
using System.Collections.Generic;

[Serializable]
public class ConveyorSaveData
{
    public int conveyorIndex;
    public int zekLevel = 1;
    public string traitId;
}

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

[Serializable]
public class PrisonSaveData
{
    public string sceneName;
    public int boughtConveyors;
    public double automatedIncomePerSecond;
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
