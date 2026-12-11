using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ShopUIController : MonoBehaviour
{
    [Header("Header UI")]
    [SerializeField] private TMP_Text coinsText;

    [Header("Page Switching")]
    [SerializeField] private GameObject statsPagePanel;
    [SerializeField] private GameObject cosmeticsPagePanel;
    [SerializeField] private UnityEngine.UI.Button statsTabButton;
    [SerializeField] private UnityEngine.UI.Button cosmeticsTabButton;

    [Header("Optional Rewarded Ad")]
    [SerializeField] private UnityEngine.UI.Button watchAdButton;
    [SerializeField] private TMP_Text watchAdButtonText;

    [Header("Stats Page")]
    [SerializeField] private Transform statsContainer;
    [SerializeField] private StatUpgradeRowUI statRowPrefab;

    [Header("Cosmetics Page")]
    [SerializeField] private Transform cosmeticsContainer;
    [SerializeField] private CosmeticColorSlotUI colorSlotPrefab;

    [SerializeField] private PlayerProgressManager progressManager;
    private EventBus eventBus;
    private AdManager adManager;

    private readonly List<StatUpgradeRowUI> spawnedStatRows = new List<StatUpgradeRowUI>();
    private readonly List<CosmeticColorSlotUI> spawnedColorSlots = new List<CosmeticColorSlotUI>();

    private void Start()
    {
        if (ServiceLocator.Instance.IsRegistered<PlayerProgressManager>())
        {
            progressManager = ServiceLocator.Instance.Get<PlayerProgressManager>();
        }

        eventBus = ServiceLocator.Instance.Get<EventBus>();
        if (ServiceLocator.Instance.IsRegistered<AdManager>())
        {
            adManager = ServiceLocator.Instance.Get<AdManager>();
        }

        if (progressManager == null)
        {
            Debug.LogError("[ShopUIController] PlayerProgressManager not found in ServiceLocator!");
            return;
        }

        if (statsTabButton != null)
        {
            statsTabButton.onClick.AddListener(ShowStatsPage);
        }

        if (cosmeticsTabButton != null)
        {
            cosmeticsTabButton.onClick.AddListener(ShowCosmeticsPage);
        }

        EnsureWatchAdButton();
        if (watchAdButton != null)
        {
            watchAdButton.onClick.RemoveAllListeners();
            watchAdButton.onClick.AddListener(OnWatchAdClicked);
        }

        if (eventBus != null)
        {
            eventBus.Subscribe<CoinsChangedEvent>(HandleCoinsChanged);
            eventBus.Subscribe<StatChangedEvent>(HandleStatChanged);
            eventBus.Subscribe<CosmeticChangedEvent>(HandleCosmeticChanged);
            eventBus.Subscribe<RewardedAdAvailabilityChangedEvent>(HandleRewardedAdAvailabilityChanged);
            eventBus.Subscribe<SaveDataImportedEvent>(HandleSaveDataImported);
        }

        BuildShopUI();
        ShowStatsPage();
        RefreshAll();
    }

    private void OnDestroy()
    {
        if (eventBus != null)
        {
            eventBus.Unsubscribe<CoinsChangedEvent>(HandleCoinsChanged);
            eventBus.Unsubscribe<StatChangedEvent>(HandleStatChanged);
            eventBus.Unsubscribe<CosmeticChangedEvent>(HandleCosmeticChanged);
            eventBus.Unsubscribe<RewardedAdAvailabilityChangedEvent>(HandleRewardedAdAvailabilityChanged);
            eventBus.Unsubscribe<SaveDataImportedEvent>(HandleSaveDataImported);
        }
    }

    public void ShowStatsPage()
    {
        if (statsPagePanel != null) statsPagePanel.SetActive(true);
        if (cosmeticsPagePanel != null) cosmeticsPagePanel.SetActive(false);
    }

    public void ShowCosmeticsPage()
    {
        if (statsPagePanel != null) statsPagePanel.SetActive(false);
        if (cosmeticsPagePanel != null) cosmeticsPagePanel.SetActive(true);
    }

    private void EnsureWatchAdButton()
    {
        if (watchAdButton != null) return;

        Transform storeCanvasTransform = statsPagePanel != null
            ? statsPagePanel.transform.parent
            : (cosmeticsPagePanel != null ? cosmeticsPagePanel.transform.parent : null);

        if (storeCanvasTransform == null) return;

        GameObject btnObj = new GameObject("WatchAdButton",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(UnityEngine.UI.Image),
            typeof(UnityEngine.UI.Button));
        btnObj.transform.SetParent(storeCanvasTransform, false);

        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.05f, 0.775f);
        rt.anchorMax = new Vector2(0.60f, 0.85f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        UnityEngine.UI.Image img = btnObj.GetComponent<UnityEngine.UI.Image>();
        UnityEngine.UI.Image referenceImage = statsTabButton != null
            ? statsTabButton.targetGraphic as UnityEngine.UI.Image
            : null;
        if (referenceImage != null && referenceImage.sprite != null)
        {
            img.sprite = referenceImage.sprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
        }
        img.color = new Color(1f, 0.88f, 0.45f, 1f);

        watchAdButton = btnObj.GetComponent<UnityEngine.UI.Button>();
        watchAdButton.targetGraphic = img;

        GameObject txtObj = new GameObject("Text (TMP)", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(btnObj.transform, false);
        RectTransform txtRt = txtObj.GetComponent<RectTransform>();
        txtRt.anchorMin = new Vector2(0.05f, 0.05f);
        txtRt.anchorMax = new Vector2(0.95f, 0.95f);
        txtRt.offsetMin = Vector2.zero;
        txtRt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
        if (coinsText != null && coinsText.font != null)
        {
            tmp.font = coinsText.font;
        }
        tmp.color = new Color(0.15f, 0.15f, 0.15f, 1f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Bold;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 11f;
        tmp.fontSizeMax = 18f;
        tmp.raycastTarget = false;

        watchAdButtonText = tmp;
    }

    private void OnWatchAdClicked()
    {
        if (adManager == null || progressManager == null) return;

        if (watchAdButton != null) watchAdButton.interactable = false;

        adManager.ShowRewardedAd(
            onRewardEarned: rewardCoins =>
            {
                progressManager.AddCoins(rewardCoins);
            },
            onFinished: RefreshAll);
    }

    private void BuildShopUI()
    {
        foreach (var statData in progressManager.StatUpgrades)
        {
            if (statData == null || statRowPrefab == null || statsContainer == null) continue;
            StatUpgradeRowUI row = Instantiate(statRowPrefab, statsContainer);
            row.Setup(statData, progressManager);
            spawnedStatRows.Add(row);
        }

        foreach (var colorData in progressManager.CosmeticColors)
        {
            if (colorData == null || colorSlotPrefab == null || cosmeticsContainer == null) continue;
            CosmeticColorSlotUI slot = Instantiate(colorSlotPrefab, cosmeticsContainer);
            slot.Setup(colorData, progressManager);
            spawnedColorSlots.Add(slot);
        }
    }

    private void RefreshAll()
    {
        foreach (var row in spawnedStatRows)
        {
            row.Refresh();
        }

        foreach (var slot in spawnedColorSlots)
        {
            slot.Refresh();
        }

        if (coinsText != null)
        {
            coinsText.text = "Coins: " + progressManager.Coins;
        }

        RefreshWatchAdButton();
    }

    private void RefreshWatchAdButton()
    {
        if (watchAdButton == null) return;

        int rewardAmount = adManager != null ? adManager.StoreRewardCoins : 10;
        bool isReady = adManager != null && adManager.IsRewardedAdReady;

        watchAdButton.interactable = isReady;
        if (watchAdButtonText != null)
        {
            watchAdButtonText.text = isReady
                ? $"+{rewardAmount} Coins (Watch Ad)"
                : $"+{rewardAmount} Coins (Loading Ad...)";
        }
    }

    private void HandleCoinsChanged(CoinsChangedEvent e) => RefreshAll();
    private void HandleStatChanged(StatChangedEvent e) => RefreshAll();
    private void HandleCosmeticChanged(CosmeticChangedEvent e) => RefreshAll();
    private void HandleRewardedAdAvailabilityChanged(RewardedAdAvailabilityChangedEvent e) => RefreshWatchAdButton();
    private void HandleSaveDataImported(SaveDataImportedEvent e) => RefreshAll();
}
