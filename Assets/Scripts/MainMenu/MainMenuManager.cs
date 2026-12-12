using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuManager : MonoBehaviour
{
    public StateMachine MenuStateMachine { get; private set; } = new StateMachine();

    [Header("UI Panels")]
    public GameObject mainMenuPanel;
    public GameObject storePanel;
    public GameObject creditsPanel;
    public GameObject playPanel;
    public GameObject logsPanel;
    public GameObject tutorialPanel;
    public GameObject coinPanel;

    [Header("Loading Screen")]
    public GameObject loadingPanel;
    public UnityEngine.UI.Slider progressBar;

    [Header("Facebook UI")]
    [SerializeField] private TMP_Text facebookUserText;
    [SerializeField] private UnityEngine.UI.Button facebookLoginButton;
    [SerializeField] private UnityEngine.UI.Button facebookLogoutButton;

    private GameObject facebookUserBadge;
    private SceneLoader loader;

    public float CurrentLoadProgress => loader != null ? loader.LoadProgress : 0f;

    private void Start()
    {
        loader = ServiceLocator.Instance.Get<SceneLoader>();

        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (storePanel != null) storePanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(false);
        if (playPanel != null) playPanel.SetActive(false);
        if (logsPanel != null) logsPanel.SetActive(false);
        if (tutorialPanel != null) tutorialPanel.SetActive(false);
        if (loadingPanel != null) loadingPanel.SetActive(false);

        if (coinPanel == null)
        {
            Transform coinTransform = (mainMenuPanel != null && mainMenuPanel.transform.parent != null)
                ? mainMenuPanel.transform.parent.Find("CoinCanvas")
                : null;

            coinPanel = coinTransform != null ? coinTransform.gameObject : GameObject.Find("CoinCanvas");
        }

        SetupFacebookUI();
        MenuStateMachine.ChangeState(new MainMenuState(this));
    }

    private void OnDestroy()
    {
        if (FacebookManager.Instance != null)
        {
            FacebookManager.Instance.OnAuthStateChanged -= RefreshFacebookUI;
        }
    }

    private void Update()
    {
        MenuStateMachine.Update();
    }

    public void GoToMainMenu() => MenuStateMachine.ChangeState(new MainMenuState(this));
    public void GoToStore() => MenuStateMachine.ChangeState(new StoreState(this));
    public void GoToCredits() => MenuStateMachine.ChangeState(new CreditsState(this));
    public void GoToPlay() => MenuStateMachine.ChangeState(new PlayState(this));
    public void GoToPlugin() => loader.LoadScene(SceneLoader.SceneNames.Plugin);
    public void GoToTutorial() => MenuStateMachine.ChangeState(new TutorialState(this));

    public void ShowAchivements()
    {
        GPGSManager.Instance?.ShowAchievements();
    }

    public void ShowLeaderboard()
    {
        GPGSManager.Instance?.ShowLeaderboards();
    }

    public void LoginFacebook()
    {
        FacebookManager.Instance?.LogIn();
    }

    public void LogoutFacebook()
    {
        FacebookManager.Instance?.LogOut();
    }

    private void SetupFacebookUI()
    {
        if (mainMenuPanel != null)
        {
            Sprite buttonSprite = mainMenuPanel.GetComponentInChildren<UnityEngine.UI.Button>(true)
                ?.GetComponent<UnityEngine.UI.Image>()?.sprite;
            TMP_Text existingTmp = mainMenuPanel.GetComponentInChildren<TMP_Text>(true);
            TMP_FontAsset font = (existingTmp != null && existingTmp.font != null)
                ? existingTmp.font
                : TMP_Settings.defaultFontAsset;

            if (facebookLoginButton == null)
            {
                facebookLoginButton = CreateFacebookButton(
                    "FacebookLoginButton",
                    mainMenuPanel.transform,
                    new Vector2(0.025f, 0.90f),
                    new Vector2(0.50f, 0.975f),
                    "FB Login",
                    font,
                    buttonSprite,
                    new Color(0.09f, 0.47f, 0.95f, 1f),
                    10f,
                    18f);
            }

            if (facebookUserText == null)
            {
                facebookUserBadge = CreateFacebookPanel(
                    "FacebookUserBadge",
                    mainMenuPanel.transform,
                    new Vector2(0.025f, 0.90f),
                    new Vector2(0.415f, 0.975f),
                    new Color(0.10f, 0.12f, 0.16f, 0.86f),
                    buttonSprite,
                    raycastTarget: false);

                facebookUserText = CreateFacebookText(
                    "FacebookUserText",
                    facebookUserBadge.transform,
                    new Vector2(0.06f, 0.08f),
                    new Vector2(0.94f, 0.92f),
                    string.Empty,
                    font,
                    9f,
                    16f);
            }

            if (facebookLogoutButton == null)
            {
                facebookLogoutButton = CreateFacebookButton(
                    "FacebookLogoutButton",
                    mainMenuPanel.transform,
                    new Vector2(0.43f, 0.90f),
                    new Vector2(0.625f, 0.975f),
                    "Logout",
                    font,
                    buttonSprite,
                    new Color(0.72f, 0.24f, 0.26f, 1f),
                    10f,
                    17f);
            }
        }

        if (facebookLoginButton != null)
        {
            facebookLoginButton.onClick.RemoveAllListeners();
            facebookLoginButton.onClick.AddListener(LoginFacebook);
        }

        if (facebookLogoutButton != null)
        {
            facebookLogoutButton.onClick.RemoveAllListeners();
            facebookLogoutButton.onClick.AddListener(LogoutFacebook);
        }

        if (FacebookManager.Instance != null)
        {
            FacebookManager.Instance.OnAuthStateChanged += RefreshFacebookUI;
        }

        RefreshFacebookUI();
    }

    private void RefreshFacebookUI()
    {
        bool loggedIn = FacebookManager.Instance != null && FacebookManager.Instance.IsLoggedIn;
        string userName = (FacebookManager.Instance != null && !string.IsNullOrWhiteSpace(FacebookManager.Instance.LoggedUserName))
            ? FacebookManager.Instance.LoggedUserName
            : "Logged In";

        if (facebookLoginButton != null)
        {
            facebookLoginButton.gameObject.SetActive(!loggedIn);
        }

        if (facebookLogoutButton != null)
        {
            facebookLogoutButton.gameObject.SetActive(loggedIn);
        }

        if (facebookUserBadge != null)
        {
            facebookUserBadge.SetActive(loggedIn);
        }
        else if (facebookUserText != null)
        {
            facebookUserText.gameObject.SetActive(loggedIn);
        }

        if (facebookUserText != null)
        {
            facebookUserText.text = loggedIn ? $"FB: {userName}" : string.Empty;
        }
    }

    private static GameObject CreateFacebookPanel(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Color color,
        Sprite sprite,
        bool raycastTarget)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        UnityEngine.UI.Image img = obj.GetComponent<UnityEngine.UI.Image>();
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
        }
        img.color = color;
        img.raycastTarget = raycastTarget;
        return obj;
    }

    private static TextMeshProUGUI CreateFacebookText(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        string content,
        TMP_FontAsset font,
        float minSize,
        float maxSize)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = content;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = minSize;
        tmp.fontSizeMax = maxSize;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static UnityEngine.UI.Button CreateFacebookButton(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        string label,
        TMP_FontAsset font,
        Sprite sprite,
        Color bgColor,
        float minSize,
        float maxSize)
    {
        GameObject obj = CreateFacebookPanel(name, parent, anchorMin, anchorMax, bgColor, sprite, raycastTarget: true);
        UnityEngine.UI.Button btn = obj.AddComponent<UnityEngine.UI.Button>();
        btn.targetGraphic = obj.GetComponent<UnityEngine.UI.Image>();

        CreateFacebookText(
            "Text (TMP)",
            obj.transform,
            new Vector2(0.06f, 0.06f),
            new Vector2(0.94f, 0.94f),
            label,
            font,
            minSize,
            maxSize);

        return btn;
    }

    public void LoadLevel(int levelIndex)
    {
        if (levelIndex < 0)
        {
            Debug.LogError("Cant load negative levels!");
            return;
        }

        if (levelIndex > (int)SceneLoader.SceneNames.LevelThree)
        {
            Debug.LogError("Level out of index");
            return;
        }

        MenuStateMachine.ChangeState(new LoadingState(this));

        loader.LoadScene((SceneLoader.SceneNames)(levelIndex));
    }
}
