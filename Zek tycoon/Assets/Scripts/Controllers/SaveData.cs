using System;
using System.Collections.Generic;

[Serializable]
public class ConveyorSaveData
{
    public int conveyorIndex;
    public int inmateCount;
}

[Serializable]
public class WorkshopSaveData
{
    public int workshopIndex;
    public bool isUnlocked;
    public int activeConveyorsCount;
    public List<ConveyorSaveData> conveyors = new List<ConveyorSaveData>();

    public bool hasGuard;
    public int guardLevel;
    public string guardId;
}

[Serializable]
public class SaveData
{
    public double money;
    public int gems;
    public int totalPrisoners;
    public string lastExitTime; 
    public List<WorkshopSaveData> workshops = new List<WorkshopSaveData>();
}