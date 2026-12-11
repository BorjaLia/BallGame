using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class LevelManager : MonoBehaviour
{
    [SerializeField] private SceneLoader.SceneNames nextLevel;

    [SerializeField] private GameObject debugPanel;
    [SerializeField] private GameplayUIController gameplayUI;

    [SerializeField] private PlayerHandler playerHandler;
    [SerializeField] private float fallDeathY = -5f;
    [SerializeField] private float respawnDelay = 0.5f;

    private SceneLoader loader;
    private EventBus eventBus;

    private Vector3 currentCheckpoint;
    private bool isHandlingDeath = false;
    private bool isLevelEnded = false;

    public bool IsPaused { get; private set; }

    private void OnEnable()
    {
        ServiceLocator.Instance.RegisterAsMonobehaviour<LevelManager>(this);
    }

    private void OnDisable()
    {
        Time.timeScale = 1f;
        if (ServiceLocator.Instance.IsRegistered<LevelManager>() &&
            ServiceLocator.Instance.Get<LevelManager>() == this)
        {
            ServiceLocator.Instance.Remove<LevelManager>();
        }
    }

    void Start()
    {
        Time.timeScale = 1f;
        FindScriptReferences();

        if (playerHandler != null) currentCheckpoint = playerHandler.transform.position;

        if (debugPanel != null) debugPanel.SetActive(false);

        InitializeGameplayUI();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !isLevelEnded)
        {
            TogglePause();
        }

        if (!IsPaused)
        {
            CheckFallDeath();
        }
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;

        if (eventBus != null)
        {
            eventBus.Unsubscribe<OnRoomExit>(HandleRoomExit);
            eventBus.Unsubscribe<OnWin>(HandleLevelWon);
        }
    }

    public void ToggleDevMode()
    {
        if (debugPanel != null) debugPanel.SetActive(!debugPanel.activeSelf);
    }

    public void TogglePause()
    {
        if (isLevelEnded) return;

        if (IsPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    public void PauseGame()
    {
        if (isLevelEnded || IsPaused) return;

        IsPaused = true;
        Time.timeScale = 0f;
        gameplayUI?.SetPausePanelVisible(true);
    }

    public void ResumeGame()
    {
        if (!IsPaused) return;

        IsPaused = false;
        Time.timeScale = 1f;
        gameplayUI?.SetPausePanelVisible(false);
    }

    public void RetryLevel()
    {
        Time.timeScale = 1f;
        IsPaused = false;
        loader?.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        IsPaused = false;
        loader?.LoadScene(SceneLoader.SceneNames.MainMenu);
    }

    public void LoadNextLevel()
    {
        Time.timeScale = 1f;
        IsPaused = false;
        loader?.LoadScene(nextLevel);
    }

    private void InitializeGameplayUI()
    {
        if (gameplayUI == null)
        {
            gameplayUI = FindFirstObjectByType<GameplayUIController>();
        }

        Canvas targetCanvas = FindGameplayCanvas();
        if (gameplayUI == null && targetCanvas != null)
        {
            gameplayUI = targetCanvas.gameObject.AddComponent<GameplayUIController>();
        }

        int startingLives = playerHandler != null ? Mathf.Max(1, playerHandler.CurrentLives > 0 ? playerHandler.CurrentLives : playerHandler.MaxLives) : 3;
        gameplayUI?.Initialize(this, targetCanvas, startingLives);
    }

    private Canvas FindGameplayCanvas()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Canvas c in canvases)
        {
            if (debugPanel != null && c.gameObject == debugPanel) continue;
            if (c.gameObject.name == "Canvas") return c;
        }

        foreach (Canvas c in canvases)
        {
            if (debugPanel != null && c.gameObject == debugPanel) continue;
            return c;
        }

        return null;
    }

    private void HandleRoomExit(OnRoomExit e)
    {
        currentCheckpoint = e.ExitWall.CheckpointPosition;
    }

    private void HandleLevelWon(OnWin e)
    {
        if (isLevelEnded) return;

        Debug.Log("Level manager handling win!");
        if (IsPaused) ResumeGame();

        isLevelEnded = true;
        SetPlayerActive(false);

        int totalCoins = 0;
        if (ServiceLocator.Instance.IsRegistered<PlayerProgressManager>())
        {
            PlayerProgressManager progressManager = ServiceLocator.Instance.Get<PlayerProgressManager>();
            if (nextLevel != SceneLoader.SceneNames.MainMenu)
            {
                progressManager.UnlockLevel((int)nextLevel);
            }
            totalCoins = progressManager.Coins;
        }

        bool hasNextLevel = nextLevel != SceneLoader.SceneNames.MainMenu;
        if (gameplayUI != null)
        {
            gameplayUI.ShowWinScreen(hasNextLevel, totalCoins);
        }
        else
        {
            loader?.LoadScene(nextLevel);
        }
    }

    private void CheckFallDeath()
    {
        if (isHandlingDeath || isLevelEnded || playerHandler == null) return;

        if (playerHandler.transform.position.y < fallDeathY)
        {
            StartCoroutine(HandlePlayerDeathRoutine());
        }
    }

    private IEnumerator HandlePlayerDeathRoutine()
    {
        isHandlingDeath = true;
        playerHandler.LoseLife();

        if (playerHandler.CurrentLives > 0)
        {
            SetPlayerActive(false);
            yield return new WaitForSeconds(respawnDelay);

            RespawnAtCheckpoint();
            SetPlayerActive(true);
            isHandlingDeath = false;
        }
        else
        {
            if (IsPaused) ResumeGame();

            isLevelEnded = true;
            SetPlayerActive(false);
            eventBus?.Publish(new OnLoss());

            if (gameplayUI != null)
            {
                gameplayUI.ShowLoseScreen(buttonsInteractable: false);
            }

            if (ServiceLocator.Instance.IsRegistered<AdManager>())
            {
                AdManager adManager = ServiceLocator.Instance.Get<AdManager>();
                adManager.ShowMandatoryInterstitial(() =>
                {
                    if (gameplayUI != null)
                    {
                        gameplayUI.SetLoseButtonsInteractable(true);
                    }
                    else
                    {
                        loader?.LoadScene(SceneLoader.SceneNames.MainMenu);
                    }
                });
            }
            else if (gameplayUI != null)
            {
                gameplayUI.SetLoseButtonsInteractable(true);
            }
            else
            {
                loader?.LoadScene(SceneLoader.SceneNames.MainMenu);
            }
        }
    }

    private void RespawnAtCheckpoint()
    {
        playerHandler.ResetTileEffects();

        if (playerHandler.TryGetComponent<Rigidbody>(out Rigidbody rb))
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        playerHandler.transform.position = currentCheckpoint;
    }

    private void SetPlayerActive(bool active)
    {
        if (playerHandler == null) return;

        playerHandler.SetMovementEnabled(active);
        playerHandler.enabled = active;
    }

    private void FindScriptReferences()
    {
        loader = ServiceLocator.Instance.Get<SceneLoader>();

        if (!playerHandler)
        {
            Debug.LogError("No player reference set");
        }

        eventBus = ServiceLocator.Instance.Get<EventBus>();

        if (eventBus != null)
        {
            eventBus.Subscribe<OnRoomExit>(HandleRoomExit);
            eventBus.Subscribe<OnWin>(HandleLevelWon);
        }
    }
}
