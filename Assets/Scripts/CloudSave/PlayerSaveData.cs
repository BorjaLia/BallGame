using System;
using System.Collections.Generic;

[Serializable]
public class StatSaveEntry
{
    public string statId;
    public int unlockedLevel;
    public int selectedLevel;
}

[Serializable]
public class PlayerSaveData
{
    public int version = 1;
    public string saveRevisionId = string.Empty;
    public string deviceId = string.Empty;
    public long lastModifiedUnixSeconds = 0;

    public int coins = 0;
    public int highestUnlockedLevel = 1;
    public string selectedColorId = string.Empty;

    public List<StatSaveEntry> stats = new List<StatSaveEntry>();
    public List<string> unlockedColorIds = new List<string>();
}
