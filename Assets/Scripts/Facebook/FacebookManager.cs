using System;
using System.Collections;
using System.Collections.Generic;
using Facebook.Unity;
using Facebook.Unity.Settings;
using UnityEngine;

public class FacebookManager : MonoBehaviour
{
    private const string CachedUserNameKey = "FB_CachedUserName";
    private const string DefaultShareUrl = "https://play.google.com/store/apps/details?id=com.borja_liad.ballgame";

    [SerializeField] private string shareUrl = DefaultShareUrl;

    private float preHideTimeScale = 1f;

    public static FacebookManager Instance { get; private set; }
    public bool IsInitialized => FB.IsInitialized;
    public bool IsLoggedIn => FB.IsInitialized && FB.IsLoggedIn;
    public string LoggedUserName { get; private set; } = string.Empty;

    public event Action OnAuthStateChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoggedUserName = PlayerPrefs.GetString(CachedUserNameKey, string.Empty);
    }

    private void Start()
    {
        InitializeFacebook();
    }

    public void InitializeFacebook()
    {
        if (FB.IsInitialized)
        {
            OnInitComplete();
            return;
        }

        string appId = FacebookSettings.AppId;
        if (string.IsNullOrWhiteSpace(appId) || appId == "0")
        {
            Debug.LogWarning("[FacebookManager] Facebook App ID is not configured yet. Set App ID and Client Token under Facebook > Edit Settings.");
            return;
        }

        FB.Init(OnInitComplete, OnHideUnity);
    }

    private void OnInitComplete()
    {
        if (!FB.IsInitialized)
        {
            Debug.LogWarning("[FacebookManager] Failed to initialize Facebook SDK.");
            return;
        }

        FB.ActivateApp();

        if (FB.IsLoggedIn)
        {
            LoggedUserName = PlayerPrefs.GetString(CachedUserNameKey, string.Empty);
            if (string.IsNullOrWhiteSpace(LoggedUserName) && AccessToken.CurrentAccessToken != null)
            {
                LoggedUserName = $"User {AccessToken.CurrentAccessToken.UserId}";
            }

            OnAuthStateChanged?.Invoke();
            FetchUserProfile();
        }
        else
        {
            ClearCachedUser();
            OnAuthStateChanged?.Invoke();
        }
    }

    private void OnHideUnity(bool isGameShown)
    {
        if (!isGameShown)
        {
            preHideTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = preHideTimeScale > 0f ? preHideTimeScale : 1f;
        }
    }

    public void LogIn(Action onLoginSuccess = null)
    {
        if (!FB.IsInitialized)
        {
            InitializeFacebook();
            if (!FB.IsInitialized) return;
        }

        if (FB.IsLoggedIn)
        {
            FetchUserProfile();
            OnAuthStateChanged?.Invoke();
            onLoginSuccess?.Invoke();
            return;
        }

        FB.LogInWithReadPermissions(
            new List<string> { "public_profile" },
            result => OnLoginComplete(result, onLoginSuccess));
    }

    private void OnLoginComplete(ILoginResult result, Action onLoginSuccess)
    {
        if (result == null) return;

        if (!string.IsNullOrEmpty(result.Error))
        {
            Debug.LogError("[FacebookManager] Login error: " + result.Error);
            return;
        }

        if (result.Cancelled || !FB.IsLoggedIn)
        {
            Debug.Log("[FacebookManager] Login cancelled.");
            OnAuthStateChanged?.Invoke();
            return;
        }

        if (string.IsNullOrWhiteSpace(LoggedUserName))
        {
            LoggedUserName = AccessToken.CurrentAccessToken != null
                ? $"User {AccessToken.CurrentAccessToken.UserId}"
                : "Facebook User";
        }

        OnAuthStateChanged?.Invoke();
        FetchUserProfile();

        if (onLoginSuccess != null)
        {
            StartCoroutine(InvokeNextFrameRoutine(onLoginSuccess));
        }
    }

    private IEnumerator InvokeNextFrameRoutine(Action callback)
    {
        yield return null;
        callback?.Invoke();
    }

    private void FetchUserProfile()
    {
        FB.API("/me?fields=id,name", HttpMethod.GET, OnProfileFetched);
    }

    private void OnProfileFetched(IGraphResult result)
    {
        if (result == null || !string.IsNullOrEmpty(result.Error) || result.ResultDictionary == null)
        {
            return;
        }

        if (result.ResultDictionary.TryGetValue("name", out object nameValue) && nameValue != null)
        {
            string fetchedName = nameValue.ToString();
            if (!string.IsNullOrWhiteSpace(fetchedName))
            {
                LoggedUserName = fetchedName;
                PlayerPrefs.SetString(CachedUserNameKey, LoggedUserName);
                PlayerPrefs.Save();
                OnAuthStateChanged?.Invoke();
            }
        }
    }

    public void LogOut()
    {
        if (FB.IsInitialized && FB.IsLoggedIn)
        {
            FB.LogOut();
        }

        ClearCachedUser();
        OnAuthStateChanged?.Invoke();
        StartCoroutine(RefreshAfterLogoutRoutine());
    }

    private IEnumerator RefreshAfterLogoutRoutine()
    {
        yield return null;
        OnAuthStateChanged?.Invoke();
    }

    private void ClearCachedUser()
    {
        LoggedUserName = string.Empty;
        if (PlayerPrefs.HasKey(CachedUserNameKey))
        {
            PlayerPrefs.DeleteKey(CachedUserNameKey);
            PlayerPrefs.Save();
        }
    }

    public void ShareLevelCompleted(string levelName, int totalCoins)
    {
        if (!FB.IsInitialized)
        {
            InitializeFacebook();
            if (!FB.IsInitialized)
            {
                Debug.LogWarning("[FacebookManager] Cannot share: Facebook SDK is not initialized.");
                return;
            }
        }

        if (!FB.IsLoggedIn)
        {
            Debug.Log("[FacebookManager] User not logged in. Prompting Facebook login before sharing.");
            LogIn(() => ExecuteShare(levelName, totalCoins));
            return;
        }

        ExecuteShare(levelName, totalCoins);
    }

    private void ExecuteShare(string levelName, int totalCoins)
    {
        if (!FB.IsInitialized || !FB.IsLoggedIn) return;

        string url = string.IsNullOrWhiteSpace(shareUrl) ? DefaultShareUrl : shareUrl;
        string title = $"Level Complete: {levelName}!";
        string description = $"I completed {levelName} with {totalCoins} total coins!";

        FB.ShareLink(new Uri(url), title, description, null, OnShareComplete);
    }

    private void OnShareComplete(IShareResult result)
    {
        if (result == null) return;

        if (!string.IsNullOrEmpty(result.Error))
        {
            Debug.LogError("[FacebookManager] Share error: " + result.Error);
        }
        else if (result.Cancelled)
        {
            Debug.Log("[FacebookManager] Share cancelled.");
        }
        else
        {
            Debug.Log("[FacebookManager] Share succeeded.");
        }
    }
}
