using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_ANDROID
using GooglePlayGames;
using GooglePlayGames.BasicApi;
#endif

public class GPGSManager : MonoBehaviour
{
    public enum AchivementNames
    {
        MaxLives,
        MaxFriction,
        MaxWeight
    }

    public static GPGSManager Instance { get; private set; }
    public bool IsSignedIn { get; private set; }

    public event Action<bool> OnAuthenticationCompleted;

    public readonly Dictionary<AchivementNames, string> Achivements = new Dictionary<AchivementNames, string>();

    void Awake()
    {
        Achivements.Add(AchivementNames.MaxFriction, GPGSIds.achievement_max_friction);
        Achivements.Add(AchivementNames.MaxLives, GPGSIds.achievement_max_lives);
        Achivements.Add(AchivementNames.MaxWeight, GPGSIds.achievement_max_weight);

        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        PlayGamesPlatform.Instance.Authenticate(ProcessAuthentication);
#endif
    }

#if UNITY_ANDROID
    void ProcessAuthentication(SignInStatus status)
    {
        IsSignedIn = status == SignInStatus.Success;
        Debug.Log("GPGS login: " + status);
        OnAuthenticationCompleted?.Invoke(IsSignedIn);
    }
#endif

    public void SignInManually()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        PlayGamesPlatform.Instance.ManuallyAuthenticate(ProcessAuthentication);
#else
        Debug.Log("[GPGSManager] SignInManually is only available on Android devices.");
#endif
    }

    public void UnlockAchievement(AchivementNames name)
    {
        if (Achivements.TryGetValue(name, out string value))
        {
            UnlockAchievement(value);
        }
    }

    public void UnlockAchievement(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!IsSignedIn) return;
        PlayGamesPlatform.Instance.ReportProgress(id, 100.0, ok =>
            Debug.Log("Achievement " + id + ": " + ok));
#endif
    }

    public void IncrementAchievement(string id, int steps)
    {
        if (string.IsNullOrEmpty(id)) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!IsSignedIn) return;
        PlayGamesPlatform.Instance.IncrementAchievement(id, steps, ok =>
            Debug.Log("Increment " + id + ": " + ok));
#endif
    }

    public void ReportLeaderboardScore(long score, string leaderboardId = GPGSIds.leaderboard_coins)
    {
        if (string.IsNullOrEmpty(leaderboardId)) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!IsSignedIn) return;
        PlayGamesPlatform.Instance.ReportScore(score, leaderboardId, ok =>
            Debug.Log($"Leaderboard {leaderboardId} score {score}: {ok}"));
#endif
    }

    public void ShowAchievements()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (IsSignedIn)
        {
            PlayGamesPlatform.Instance.ShowAchievementsUI();
        }
        else
        {
            SignInManually();
        }
#else
        Debug.Log("[GPGSManager] ShowAchievements is only available on Android devices.");
#endif
    }

    public void ShowLeaderboards()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (IsSignedIn)
        {
            PlayGamesPlatform.Instance.ShowLeaderboardUI(GPGSIds.leaderboard_coins);
        }
        else
        {
            SignInManually();
        }
#else
        Debug.Log("[GPGSManager] ShowLeaderboards is only available on Android devices.");
#endif
    }
}
