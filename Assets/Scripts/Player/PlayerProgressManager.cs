using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class PlayerProgressManager : MonoBehaviour
{
    [Header("Debug coins")]
    public int extraCoins;

    [Header("Shop Catalog")]
    [SerializeField] private List<StatUpgradeData> statUpgrades = new List<StatUpgradeData>();
    [SerializeField] private List<CosmeticColorData> cosmeticColors = new List<CosmeticColorData>();

    private const string CoinsKey = "Player_Coins";
    private const string SelectedColorKey = "Player_SelectedColor";
    private const string HighestLevelKey = "Player_HighestUnlockedLevel";

    private EventBus eventBus;
    private bool isRegisteredOwner = false;

    public int Coins { get; private set; }
    public int HighestUnlockedLevel { get; private set; }
    public IReadOnlyList<StatUpgradeData> StatUpgrades => statUpgrades;
    public IReadOnlyList<CosmeticColorData> CosmeticColors => cosmeticColors;

    private void Awake()
    {
        if (ServiceLocator.Instance.IsRegistered<PlayerProgressManager>())
        {
            if (ServiceLocator.Instance.Get<PlayerProgressManager>() != this)
            {
                Destroy(gameObject);
                return;
            }
        }
        else
        {
            ServiceLocator.Instance.RegisterAsMonobehaviour<PlayerProgressManager>(this);
        }

        isRegisteredOwner = true;
        LoadProgress();
        Coins += extraCoins;
    }

    private void Start()
    {
        if (!isRegisteredOwner) return;

        eventBus = ServiceLocator.Instance.Get<EventBus>();
        if (eventBus != null)
        {
            eventBus.Subscribe<OnCoinCollected>(HandleCoinCollected);
        }
        else
        {
            Debug.LogError("[PlayerProgressManager] EventBus not found in ServiceLocator!");
        }
    }

    private void OnDestroy()
    {
        if (!isRegisteredOwner) return;

        if (eventBus != null)
        {
            eventBus.Unsubscribe<OnCoinCollected>(HandleCoinCollected);
        }

        if (ServiceLocator.Instance.IsRegistered<PlayerProgressManager>() &&
            ServiceLocator.Instance.Get<PlayerProgressManager>() == this)
        {
            ServiceLocator.Instance.Remove<PlayerProgressManager>();
        }
    }

    private void HandleCoinCollected(OnCoinCollected e)
    {
        AddCoins(e.Amount);
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0) return;

        Coins += amount;
        PlayerPrefs.SetInt(CoinsKey, Coins);
        PlayerPrefs.Save();

        GPGSManager.Instance?.ReportLeaderboardScore(Coins, GPGSIds.leaderboard_coins);

        eventBus?.Publish(new CoinsChangedEvent(Coins));
        eventBus?.Publish(new LocalProgressMutatedEvent());
    }

    private bool TrySpendCoins(int cost)
    {
        if (Coins < cost) return false;

        Coins -= cost;
        PlayerPrefs.SetInt(CoinsKey, Coins);
        PlayerPrefs.Save();

        eventBus?.Publish(new CoinsChangedEvent(Coins));
        eventBus?.Publish(new LocalProgressMutatedEvent());
        return true;
    }

    public int GetUnlockedStatLevel(StatUpgradeData data)
    {
        if (data == null) return 0;
        return Mathf.Clamp(PlayerPrefs.GetInt(GetStatUnlockedKey(data.statId), 0), 0, data.maxCap);
    }

    public int GetSelectedStatLevel(StatUpgradeData data)
    {
        if (data == null) return 0;
        int unlocked = GetUnlockedStatLevel(data);
        return Mathf.Clamp(PlayerPrefs.GetInt(GetStatSelectedKey(data.statId), 0), 0, unlocked);
    }

    public bool TryUnlockNextStatLevel(StatUpgradeData data)
    {
        if (data == null) return false;

        int currentUnlocked = GetUnlockedStatLevel(data);
        if (currentUnlocked >= data.maxCap) return false;

        int nextLevel = currentUnlocked + 1;
        int cost = data.GetCostForLevel(nextLevel);

        if (!TrySpendCoins(cost)) return false;

        PlayerPrefs.SetInt(GetStatUnlockedKey(data.statId), nextLevel);
        PlayerPrefs.SetInt(GetStatSelectedKey(data.statId), nextLevel);
        PlayerPrefs.Save();

        currentUnlocked = GetUnlockedStatLevel(data);
        if (currentUnlocked >= data.maxCap)
        {
            Debug.Log("Maxed out the stat and tried to get achievement!");
            GPGSManager.Instance?.UnlockAchievement(data.achivementName);
        }

        eventBus?.Publish(new StatChangedEvent(data, nextLevel, nextLevel));
        eventBus?.Publish(new LocalProgressMutatedEvent());
        return true;
    }

    public void SetSelectedStatLevel(StatUpgradeData data, int newLevel)
    {
        if (data == null) return;

        int unlocked = GetUnlockedStatLevel(data);
        int clamped = Mathf.Clamp(newLevel, 0, unlocked);

        PlayerPrefs.SetInt(GetStatSelectedKey(data.statId), clamped);
        PlayerPrefs.Save();

        eventBus?.Publish(new StatChangedEvent(data, clamped, unlocked));
        eventBus?.Publish(new LocalProgressMutatedEvent());
    }

    public PlayerStats GetCalculatedStats()
    {
        PlayerStats result = PlayerStats.Default;

        foreach (var stat in statUpgrades)
        {
            if (stat == null) continue;
            int selected = GetSelectedStatLevel(stat);
            float value = stat.GetValueForLevel(selected);

            switch (stat.statType)
            {
                case StatType.Lives:
                    result.maxLives = Mathf.Max(3, Mathf.RoundToInt(value));
                    break;
                case StatType.SpeedResistance:
                    result.speedBoostMultiplier = Mathf.Max(0f, value);
                    break;
                case StatType.IceResistance:
                    result.iceGrip = Mathf.Clamp01(value);
                    break;
            }
        }

        return result;
    }

    public bool IsColorUnlocked(CosmeticColorData data)
    {
        if (data == null) return false;
        if (data.unlockedByDefault) return true;

        return PlayerPrefs.GetInt(GetColorUnlockedKey(data.colorId), 0) == 1;
    }

    public CosmeticColorData GetSelectedColorData()
    {
        string savedId = PlayerPrefs.GetString(SelectedColorKey, string.Empty);

        foreach (var colorData in cosmeticColors)
        {
            if (colorData != null && colorData.colorId == savedId && IsColorUnlocked(colorData))
                return colorData;
        }

        foreach (var colorData in cosmeticColors)
        {
            if (colorData != null && IsColorUnlocked(colorData))
                return colorData;
        }

        return null;
    }

    public Color GetSelectedColor()
    {
        CosmeticColorData data = GetSelectedColorData();
        return data != null ? data.color : Color.white;
    }

    public bool TryUnlockColor(CosmeticColorData data)
    {
        if (data == null || IsColorUnlocked(data)) return false;
        if (!TrySpendCoins(data.cost)) return false;

        PlayerPrefs.SetInt(GetColorUnlockedKey(data.colorId), 1);
        SelectColor(data);
        return true;
    }

    public void SelectColor(CosmeticColorData data)
    {
        if (data == null || !IsColorUnlocked(data)) return;

        PlayerPrefs.SetString(SelectedColorKey, data.colorId);
        PlayerPrefs.Save();

        eventBus?.Publish(new CosmeticChangedEvent(data));
        eventBus?.Publish(new LocalProgressMutatedEvent());
    }

    public void UnlockLevel(int levelIndex)
    {
        if (levelIndex <= HighestUnlockedLevel) return;

        HighestUnlockedLevel = levelIndex;
        PlayerPrefs.SetInt(HighestLevelKey, HighestUnlockedLevel);
        PlayerPrefs.Save();

        eventBus?.Publish(new LocalProgressMutatedEvent());
    }

    public PlayerSaveData ExportSaveData(string revisionId = null)
    {
        CosmeticColorData selectedColor = GetSelectedColorData();

        PlayerSaveData data = new PlayerSaveData
        {
            version = 1,
            saveRevisionId = string.IsNullOrEmpty(revisionId) ? Guid.NewGuid().ToString("N") : revisionId,
            deviceId = SystemInfo.deviceUniqueIdentifier,
            lastModifiedUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            coins = Coins,
            highestUnlockedLevel = HighestUnlockedLevel,
            selectedColorId = selectedColor != null ? selectedColor.colorId : string.Empty,
            stats = new List<StatSaveEntry>(),
            unlockedColorIds = new List<string>()
        };

        foreach (var stat in statUpgrades)
        {
            if (stat == null) continue;
            data.stats.Add(new StatSaveEntry
            {
                statId = stat.statId,
                unlockedLevel = GetUnlockedStatLevel(stat),
                selectedLevel = GetSelectedStatLevel(stat)
            });
        }

        foreach (var color in cosmeticColors)
        {
            if (color == null) continue;
            if (IsColorUnlocked(color))
            {
                data.unlockedColorIds.Add(color.colorId);
            }
        }

        return data;
    }

    public void ImportSaveData(PlayerSaveData data)
    {
        if (data == null) return;

        Coins = Mathf.Max(0, data.coins);
        HighestUnlockedLevel = Mathf.Max(1, data.highestUnlockedLevel);

        PlayerPrefs.SetInt(CoinsKey, Coins);
        PlayerPrefs.SetInt(HighestLevelKey, HighestUnlockedLevel);
        PlayerPrefs.SetString(SelectedColorKey, data.selectedColorId ?? string.Empty);

        Dictionary<string, StatSaveEntry> statLookup = new Dictionary<string, StatSaveEntry>();
        if (data.stats != null)
        {
            foreach (var entry in data.stats)
            {
                if (entry != null && !string.IsNullOrEmpty(entry.statId))
                {
                    statLookup[entry.statId] = entry;
                }
            }
        }

        foreach (var stat in statUpgrades)
        {
            if (stat == null) continue;
            int unlocked = 0;
            int selected = 0;

            if (statLookup.TryGetValue(stat.statId, out StatSaveEntry entry))
            {
                unlocked = Mathf.Clamp(entry.unlockedLevel, 0, stat.maxCap);
                selected = Mathf.Clamp(entry.selectedLevel, 0, unlocked);
            }

            PlayerPrefs.SetInt(GetStatUnlockedKey(stat.statId), unlocked);
            PlayerPrefs.SetInt(GetStatSelectedKey(stat.statId), selected);
        }

        HashSet<string> unlockedColors = new HashSet<string>(data.unlockedColorIds ?? new List<string>());
        foreach (var color in cosmeticColors)
        {
            if (color == null) continue;
            bool isUnlocked = color.unlockedByDefault || unlockedColors.Contains(color.colorId);
            PlayerPrefs.SetInt(GetColorUnlockedKey(color.colorId), isUnlocked ? 1 : 0);
        }

        PlayerPrefs.Save();

        GPGSManager.Instance?.ReportLeaderboardScore(Coins, GPGSIds.leaderboard_coins);

        eventBus?.Publish(new CoinsChangedEvent(Coins));
        eventBus?.Publish(new SaveDataImportedEvent());
    }

    public static bool AreGameplayDataEqual(PlayerSaveData a, PlayerSaveData b)
    {
        if (a == null && b == null) return true;
        if (a == null || b == null) return false;

        if (a.coins != b.coins) return false;
        if (a.highestUnlockedLevel != b.highestUnlockedLevel) return false;
        if (!string.Equals(a.selectedColorId ?? string.Empty, b.selectedColorId ?? string.Empty, StringComparison.Ordinal)) return false;

        Dictionary<string, int> aStats = BuildStatUnlockedMap(a.stats);
        Dictionary<string, int> bStats = BuildStatUnlockedMap(b.stats);
        if (aStats.Count != bStats.Count) return false;
        foreach (var kvp in aStats)
        {
            if (!bStats.TryGetValue(kvp.Key, out int bVal) || bVal != kvp.Value) return false;
        }

        HashSet<string> aColors = new HashSet<string>(a.unlockedColorIds ?? new List<string>());
        HashSet<string> bColors = new HashSet<string>(b.unlockedColorIds ?? new List<string>());
        if (!aColors.SetEquals(bColors)) return false;

        return true;
    }

    public void FormatSaveComparison(
        PlayerSaveData local,
        PlayerSaveData cloud,
        out string localDetails,
        out string cloudDetails,
        out string diffHighlights)
    {
        localDetails = BuildSingleSaveSummary(local, includeTimestamp: false);
        cloudDetails = BuildSingleSaveSummary(cloud, includeTimestamp: true);

        StringBuilder diffs = new StringBuilder();

        if (local.coins != cloud.coins)
        {
            int delta = cloud.coins - local.coins;
            string sign = delta > 0 ? "+" : "";
            diffs.AppendLine($"• Coins: Local {local.coins} vs Cloud {cloud.coins} ({sign}{delta})");
        }

        if (local.highestUnlockedLevel != cloud.highestUnlockedLevel)
        {
            diffs.AppendLine($"• Highest Level: Local {local.highestUnlockedLevel} vs Cloud {cloud.highestUnlockedLevel}");
        }

        Dictionary<string, int> localStats = BuildStatUnlockedMap(local.stats);
        Dictionary<string, int> cloudStats = BuildStatUnlockedMap(cloud.stats);
        foreach (var stat in statUpgrades)
        {
            if (stat == null) continue;
            localStats.TryGetValue(stat.statId, out int lLv);
            cloudStats.TryGetValue(stat.statId, out int cLv);
            if (lLv != cLv)
            {
                diffs.AppendLine($"• {stat.displayName}: Local Lv {lLv} vs Cloud Lv {cLv}");
            }
        }

        HashSet<string> localColors = new HashSet<string>(local.unlockedColorIds ?? new List<string>());
        HashSet<string> cloudColors = new HashSet<string>(cloud.unlockedColorIds ?? new List<string>());
        if (!localColors.SetEquals(cloudColors))
        {
            diffs.AppendLine($"• Colors Unlocked: Local {localColors.Count} vs Cloud {cloudColors.Count}");
        }

        if (!string.Equals(local.selectedColorId ?? string.Empty, cloud.selectedColorId ?? string.Empty, StringComparison.Ordinal))
        {
            diffs.AppendLine($"• Equipped Color: {GetColorDisplayName(local.selectedColorId)} vs {GetColorDisplayName(cloud.selectedColorId)}");
        }

        if (diffs.Length == 0)
        {
            diffs.Append("• Minor sync metadata differences detected.");
        }

        diffHighlights = diffs.ToString().TrimEnd();
    }

    private string BuildSingleSaveSummary(PlayerSaveData data, bool includeTimestamp)
    {
        if (data == null) return "No data";

        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"Coins: {data.coins}");
        sb.AppendLine($"Max Level: {data.highestUnlockedLevel}");

        Dictionary<string, int> statMap = BuildStatUnlockedMap(data.stats);
        foreach (var stat in statUpgrades)
        {
            if (stat == null) continue;
            statMap.TryGetValue(stat.statId, out int lv);
            sb.AppendLine($"{stat.displayName}: Lv {lv}/{stat.maxCap}");
        }

        int colorCount = data.unlockedColorIds != null ? data.unlockedColorIds.Count : 0;
        sb.AppendLine($"Colors: {colorCount}/{cosmeticColors.Count}");
        sb.Append($"Ball: {GetColorDisplayName(data.selectedColorId)}");

        if (includeTimestamp && data.lastModifiedUnixSeconds > 0)
        {
            DateTime localTime = DateTimeOffset.FromUnixTimeSeconds(data.lastModifiedUnixSeconds).LocalDateTime;
            sb.Append($"\nSaved: {localTime:yyyy-MM-dd HH:mm}");
        }

        return sb.ToString();
    }

    private string GetColorDisplayName(string colorId)
    {
        foreach (var color in cosmeticColors)
        {
            if (color != null && color.colorId == colorId)
                return color.displayName;
        }
        return string.IsNullOrEmpty(colorId) ? "Default" : colorId;
    }

    private static Dictionary<string, int> BuildStatUnlockedMap(List<StatSaveEntry> entries)
    {
        Dictionary<string, int> map = new Dictionary<string, int>();
        if (entries == null) return map;

        foreach (var entry in entries)
        {
            if (entry != null && !string.IsNullOrEmpty(entry.statId))
            {
                map[entry.statId] = entry.unlockedLevel;
            }
        }
        return map;
    }

    private void LoadProgress()
    {
        Coins = PlayerPrefs.GetInt(CoinsKey, 0);
        HighestUnlockedLevel = PlayerPrefs.GetInt(HighestLevelKey, 1);
    }

    private string GetStatUnlockedKey(string id) => $"Stat_{id}_Unlocked";
    private string GetStatSelectedKey(string id) => $"Stat_{id}_Selected";
    private string GetColorUnlockedKey(string id) => $"Color_{id}_Unlocked";

    [ContextMenu("Reset All Progress")]
    public void ResetAllProgress()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        LoadProgress();

        eventBus?.Publish(new CoinsChangedEvent(Coins));
        eventBus?.Publish(new LocalProgressMutatedEvent());
        Debug.Log("[PlayerProgressManager] All progress reset.");
    }
}
