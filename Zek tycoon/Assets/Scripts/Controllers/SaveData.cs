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
    public int boughtConveyors;
    /// <summary>Скільки грошей на секунду приносять автоматизовані (з охоронцем) цехи цієї в'язниці.</summary>
    public double automatedIncomePerSecond;
    public List<WorkshopSaveData> workshops = new List<WorkshopSaveData>();
}

[Serializable]
public class SaveData
{
    public const int CurrentVersion = 2;

    public int version = CurrentVersion;
    public double money;
    public int gems;
    public int totalPrisoners;
    public string lastExitTime;
    public List<PrisonSaveData> prisons = new List<PrisonSaveData>();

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
