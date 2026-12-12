using TMPro;
using UnityEngine;

public class GameplayUIController : MonoBehaviour
{
    [Header("HUD")]
    [SerializeField] private TMP_Text livesText;
    [SerializeField] private UnityEngine.UI.Button pauseButton;

    [Header("Pause Panel")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private UnityEngine.UI.Button resumeButton;
    [SerializeField] private UnityEngine.UI.Button pauseRetryButton;
    [SerializeField] private UnityEngine.UI.Button pauseMenuButton;

    [Header("Win Panel")]
    [SerializeField] private GameObject winPanel;
    [SerializeField] private TMP_Text winCoinsText;
    [SerializeField] private UnityEngine.UI.Button nextLevelButton;
    [SerializeField] private UnityEngine.UI.Button winShareButton;
    [SerializeField] private UnityEngine.UI.Button winRetryButton;
    [SerializeField] private UnityEngine.UI.Button winMenuButton;

    [Header("Lose Panel")]
    [SerializeField] private GameObject losePanel;
    [SerializeField] private UnityEngine.UI.Button loseRetryButton;
    [SerializeField] private UnityEngine.UI.Button loseMenuButton;

    private LevelManager levelManager;
    private EventBus eventBus;
    private bool isInitialized = false;

    public void Initialize(LevelManager manager, Canvas targetCanvas, int initialLives)
    {
        if (isInitialized) return;
        isInitialized = true;

        levelManager = manager;
        eventBus = ServiceLocator.Instance.Get<EventBus>();

        if (targetCanvas != null)
        {
            BuildMissingUI(targetCanvas);
        }

        WireButtons();
        SetLives(initialLives);
        SetPausePanelVisible(false);
        if (winPanel != null) winPanel.SetActive(false);
        if (losePanel != null) losePanel.SetActive(false);

        if (eventBus != null)
        {
            eventBus.Subscribe<PlayerLivesChangedEvent>(HandleLivesChanged);
            eventBus.Subscribe<CoinsChangedEvent>(HandleCoinsChanged);
        }
    }

    private void OnDestroy()
    {
        if (eventBus != null)
        {
            eventBus.Unsubscribe<PlayerLivesChangedEvent>(HandleLivesChanged);
            eventBus.Unsubscribe<CoinsChangedEvent>(HandleCoinsChanged);
        }
    }

    public void SetLives(int lives)
    {
        if (livesText != null)
        {
            livesText.text = $"Lives: {Mathf.Max(0, lives)}";
        }
    }

    public void SetPausePanelVisible(bool visible)
    {
        if (pausePanel != null)
        {
            pausePanel.SetActive(visible);
        }
    }

    public void ShowWinScreen(bool hasNextLevel, int totalCoins)
    {
        SetPausePanelVisible(false);
        if (pauseButton != null) pauseButton.gameObject.SetActive(false);
        if (losePanel != null) losePanel.SetActive(false);

        if (nextLevelButton != null)
        {
            nextLevelButton.gameObject.SetActive(hasNextLevel);
        }

        if (winCoinsText != null)
        {
            winCoinsText.text = $"Total Coins: {totalCoins}";
        }

        if (winPanel != null)
        {
            winPanel.SetActive(true);
            winPanel.transform.SetAsLastSibling();
        }
    }

    public void ShowLoseScreen()
    {
        SetPausePanelVisible(false);
        if (pauseButton != null) pauseButton.gameObject.SetActive(false);
        if (winPanel != null) winPanel.SetActive(false);

        if (loseRetryButton != null) loseRetryButton.interactable = true;
        if (loseMenuButton != null) loseMenuButton.interactable = true;

        if (losePanel != null)
        {
            losePanel.SetActive(true);
            losePanel.transform.SetAsLastSibling();
        }
    }

    private void HandleLivesChanged(PlayerLivesChangedEvent e)
    {
        SetLives(e.LivesRemaining);
    }

    private void HandleCoinsChanged(CoinsChangedEvent e)
    {
        if (winCoinsText != null && winPanel != null && winPanel.activeSelf)
        {
            winCoinsText.text = $"Total Coins: {e.NewTotal}";
        }
    }

    private void WireButtons()
    {
        if (levelManager == null) return;

        if (pauseButton != null)
        {
            pauseButton.onClick.RemoveAllListeners();
            pauseButton.onClick.AddListener(levelManager.TogglePause);
        }

        if (resumeButton != null)
        {
            resumeButton.onClick.RemoveAllListeners();
            resumeButton.onClick.AddListener(levelManager.ResumeGame);
        }

        if (pauseRetryButton != null)
        {
            pauseRetryButton.onClick.RemoveAllListeners();
            pauseRetryButton.onClick.AddListener(levelManager.RetryLevel);
        }

        if (pauseMenuButton != null)
        {
            pauseMenuButton.onClick.RemoveAllListeners();
            pauseMenuButton.onClick.AddListener(levelManager.ReturnToMainMenu);
        }

        if (nextLevelButton != null)
        {
            nextLevelButton.onClick.RemoveAllListeners();
            nextLevelButton.onClick.AddListener(levelManager.LoadNextLevel);
        }

        if (winShareButton != null)
        {
            winShareButton.onClick.RemoveAllListeners();
            winShareButton.onClick.AddListener(levelManager.ShareLevelWin);
        }

        if (winRetryButton != null)
        {
            winRetryButton.onClick.RemoveAllListeners();
            winRetryButton.onClick.AddListener(levelManager.RetryLevel);
        }

        if (winMenuButton != null)
        {
            winMenuButton.onClick.RemoveAllListeners();
            winMenuButton.onClick.AddListener(levelManager.ReturnToMainMenu);
        }

        if (loseRetryButton != null)
        {
            loseRetryButton.onClick.RemoveAllListeners();
            loseRetryButton.onClick.AddListener(levelManager.RetryLevel);
        }

        if (loseMenuButton != null)
        {
            loseMenuButton.onClick.RemoveAllListeners();
            loseMenuButton.onClick.AddListener(levelManager.ReturnToMainMenu);
        }
    }

    private void BuildMissingUI(Canvas targetCanvas)
    {
        UnityEngine.UI.CanvasScaler scaler = targetCanvas.GetComponent<UnityEngine.UI.CanvasScaler>();
        if (scaler != null && scaler.uiScaleMode == UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize)
        {
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(800f, 600f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        Sprite buttonSprite = null;

        Transform existingDebugBtn = targetCanvas.transform.Find("DebugButton");
        if (existingDebugBtn != null)
        {
            UnityEngine.UI.Image dbgImg = existingDebugBtn.GetComponent<UnityEngine.UI.Image>();
            if (dbgImg != null && dbgImg.sprite != null) buttonSprite = dbgImg.sprite;

            TMP_Text dbgText = existingDebugBtn.GetComponentInChildren<TMP_Text>(true);
            if (dbgText != null && dbgText.font != null)
            {
                font = dbgText.font;
                dbgText.enableAutoSizing = true;
                dbgText.fontSizeMin = 10f;
                dbgText.fontSizeMax = 18f;
            }

            RectTransform dbgRt = existingDebugBtn.GetComponent<RectTransform>();
            if (dbgRt != null)
            {
                dbgRt.anchorMin = new Vector2(0.59f, 0.90f);
                dbgRt.anchorMax = new Vector2(0.77f, 0.96f);
                dbgRt.offsetMin = Vector2.zero;
                dbgRt.offsetMax = Vector2.zero;
            }
        }
        else
        {
            TMP_Text anyTmp = FindFirstObjectByType<TMP_Text>();
            if (anyTmp != null && anyTmp.font != null) font = anyTmp.font;
        }

        if (livesText == null)
        {
            GameObject livesBadge = CreatePanel("LivesBadge", targetCanvas.transform,
                new Vector2(0.04f, 0.90f), new Vector2(0.36f, 0.96f),
                new Color(0.10f, 0.12f, 0.16f, 0.82f), buttonSprite, raycastTarget: false);

            livesText = CreateText("LivesText", livesBadge.transform,
                new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f),
                "Lives: 3", font, 12f, 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        }

        if (pauseButton == null)
        {
            pauseButton = CreateButton("PauseButton", targetCanvas.transform,
                new Vector2(0.80f, 0.90f), new Vector2(0.96f, 0.96f),
                "Pause", font, buttonSprite, new Color(0.96f, 0.96f, 0.98f, 1f), new Color(0.14f, 0.15f, 0.18f, 1f));
        }

        if (pausePanel == null)
        {
            pausePanel = CreateModalOverlay("PausePanel", targetCanvas.transform, out Transform card);

            CreateText("Title", card, new Vector2(0.08f, 0.76f), new Vector2(0.92f, 0.92f),
                "PAUSED", font, 20f, 34f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);

            resumeButton = CreateButton("ResumeButton", card,
                new Vector2(0.14f, 0.52f), new Vector2(0.86f, 0.67f),
                "Resume", font, buttonSprite, new Color(0.22f, 0.62f, 0.36f, 1f), Color.white);

            pauseRetryButton = CreateButton("RetryButton", card,
                new Vector2(0.14f, 0.31f), new Vector2(0.86f, 0.46f),
                "Retry", font, buttonSprite, new Color(0.26f, 0.48f, 0.74f, 1f), Color.white);

            pauseMenuButton = CreateButton("MainMenuButton", card,
                new Vector2(0.14f, 0.10f), new Vector2(0.86f, 0.25f),
                "Main Menu", font, buttonSprite, new Color(0.35f, 0.37f, 0.43f, 1f), Color.white);

            pausePanel.SetActive(false);
        }

        if (winPanel == null)
        {
            winPanel = CreateModalOverlay("WinPanel", targetCanvas.transform, out Transform card);
            RectTransform cardRt = card.GetComponent<RectTransform>();
            if (cardRt != null)
            {
                cardRt.anchorMin = new Vector2(0.12f, 0.17f);
                cardRt.anchorMax = new Vector2(0.88f, 0.83f);
            }

            CreateText("Title", card, new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.93f),
                "LEVEL COMPLETE!", font, 18f, 32f, FontStyles.Bold, new Color(0.45f, 0.95f, 0.58f, 1f), TextAlignmentOptions.Center);

            winCoinsText = CreateText("CoinsSummary", card, new Vector2(0.08f, 0.66f), new Vector2(0.92f, 0.77f),
                "Total Coins: 0", font, 14f, 22f, FontStyles.Normal, new Color(1f, 0.88f, 0.45f, 1f), TextAlignmentOptions.Center);

            GameObject buttonsGroup = new GameObject("ButtonsGroup",
                typeof(RectTransform),
                typeof(UnityEngine.UI.VerticalLayoutGroup));
            buttonsGroup.transform.SetParent(card, false);
            RectTransform grpRt = buttonsGroup.GetComponent<RectTransform>();
            grpRt.anchorMin = new Vector2(0.14f, 0.07f);
            grpRt.anchorMax = new Vector2(0.86f, 0.63f);
            grpRt.offsetMin = Vector2.zero;
            grpRt.offsetMax = Vector2.zero;

            UnityEngine.UI.VerticalLayoutGroup vlg = buttonsGroup.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            nextLevelButton = CreateLayoutButton("NextLevelButton", buttonsGroup.transform,
                "Next Level", font, buttonSprite, new Color(0.22f, 0.64f, 0.36f, 1f), Color.white);

            winShareButton = CreateLayoutButton("ShareFacebookButton", buttonsGroup.transform,
                "Share on Facebook", font, buttonSprite, new Color(0.09f, 0.47f, 0.95f, 1f), Color.white);

            winRetryButton = CreateLayoutButton("RetryButton", buttonsGroup.transform,
                "Retry", font, buttonSprite, new Color(0.26f, 0.48f, 0.74f, 1f), Color.white);

            winMenuButton = CreateLayoutButton("MainMenuButton", buttonsGroup.transform,
                "Main Menu", font, buttonSprite, new Color(0.35f, 0.37f, 0.43f, 1f), Color.white);

            winPanel.SetActive(false);
        }

        if (losePanel == null)
        {
            losePanel = CreateModalOverlay("LosePanel", targetCanvas.transform, out Transform card);

            CreateText("Title", card, new Vector2(0.06f, 0.76f), new Vector2(0.94f, 0.92f),
                "GAME OVER", font, 20f, 34f, FontStyles.Bold, new Color(0.96f, 0.38f, 0.38f, 1f), TextAlignmentOptions.Center);

            CreateText("Subtitle", card, new Vector2(0.08f, 0.63f), new Vector2(0.92f, 0.74f),
                "Out of lives", font, 13f, 20f, FontStyles.Normal, new Color(0.85f, 0.87f, 0.91f, 1f), TextAlignmentOptions.Center);

            loseRetryButton = CreateButton("RetryButton", card,
                new Vector2(0.14f, 0.36f), new Vector2(0.86f, 0.54f),
                "Retry", font, buttonSprite, new Color(0.26f, 0.48f, 0.74f, 1f), Color.white);

            loseMenuButton = CreateButton("MainMenuButton", card,
                new Vector2(0.14f, 0.12f), new Vector2(0.86f, 0.30f),
                "Main Menu", font, buttonSprite, new Color(0.35f, 0.37f, 0.43f, 1f), Color.white);

            losePanel.SetActive(false);
        }
    }

    private static GameObject CreateModalOverlay(string name, Transform parent, out Transform cardTransform)
    {
        GameObject overlay = CreatePanel(name, parent, Vector2.zero, Vector2.one, new Color(0.04f, 0.05f, 0.08f, 0.80f), null, raycastTarget: true);
        GameObject card = CreatePanel("Card", overlay.transform, new Vector2(0.12f, 0.22f), new Vector2(0.88f, 0.78f), new Color(0.14f, 0.16f, 0.21f, 0.96f), null, raycastTarget: true);
        cardTransform = card.transform;
        return overlay;
    }

    private static GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color, Sprite sprite, bool raycastTarget)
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

    private static TextMeshProUGUI CreateText(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        string content,
        TMP_FontAsset font,
        float minSize,
        float maxSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions alignment)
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
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = minSize;
        tmp.fontSizeMax = maxSize;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static UnityEngine.UI.Button CreateButton(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        string label,
        TMP_FontAsset font,
        Sprite sprite,
        Color bgColor,
        Color textColor)
    {
        GameObject obj = CreatePanel(name, parent, anchorMin, anchorMax, bgColor, sprite, raycastTarget: true);
        UnityEngine.UI.Button btn = obj.AddComponent<UnityEngine.UI.Button>();
        btn.targetGraphic = obj.GetComponent<UnityEngine.UI.Image>();

        CreateText("Text (TMP)", obj.transform, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f),
            label, font, 12f, 22f, FontStyles.Bold, textColor, TextAlignmentOptions.Center);

        return btn;
    }

    private static UnityEngine.UI.Button CreateLayoutButton(
        string name,
        Transform parent,
        string label,
        TMP_FontAsset font,
        Sprite sprite,
        Color bgColor,
        Color textColor)
    {
        UnityEngine.UI.Button btn = CreateButton(name, parent, Vector2.zero, Vector2.one, label, font, sprite, bgColor, textColor);
        UnityEngine.UI.LayoutElement le = btn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        le.minHeight = 40f;
        le.preferredHeight = 52f;
        return btn;
    }
}
