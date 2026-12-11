using System;
using System.Collections;
using System.Text;
using UnityEngine;
#if UNITY_ANDROID
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
#endif

public class CloudSaveManager : MonoBehaviour
{
    private const string CloudFileName = "ballgame_cloud_save";
    private const string LastSyncedRevisionKey = "CloudSave_LastSyncedRevision";
    private const string ResolvedConflictRevisionKey = "CloudSave_ResolvedConflictRevision";

    [Header("Cloud Save Settings")]
    [SerializeField] private float periodicSaveIntervalSeconds = 60f;

    private EventBus eventBus;
    private CloudSaveConflictPopupUI conflictPopupUI;

    private bool hasInitialSyncCompleted = false;
    private bool isAwaitingUserChoice = false;
    private bool isDirty = false;
    private bool isBusy = false;

    private void Awake()
    {
        conflictPopupUI = gameObject.AddComponent<CloudSaveConflictPopupUI>();
    }

    private void Start()
    {
        eventBus = ServiceLocator.Instance.Get<EventBus>();
        if (eventBus != null)
        {
            eventBus.Subscribe<LocalProgressMutatedEvent>(HandleLocalProgressMutated);
        }

        if (GPGSManager.Instance != null)
        {
            GPGSManager.Instance.OnAuthenticationCompleted += HandleGpgsAuthCompleted;
            if (GPGSManager.Instance.IsSignedIn)
            {
                StartCoroutine(BeginInitialCloudSyncWhenReady());
            }
        }

        StartCoroutine(PeriodicCloudSaveRoutine());
    }

    private void OnDestroy()
    {
        if (eventBus != null)
        {
            eventBus.Unsubscribe<LocalProgressMutatedEvent>(HandleLocalProgressMutated);
        }

        if (GPGSManager.Instance != null)
        {
            GPGSManager.Instance.OnAuthenticationCompleted -= HandleGpgsAuthCompleted;
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && hasInitialSyncCompleted && !isAwaitingUserChoice && isDirty)
        {
            SaveToCloudNow();
        }
    }

    private void HandleLocalProgressMutated(LocalProgressMutatedEvent e)
    {
        isDirty = true;
    }

    private void HandleGpgsAuthCompleted(bool signedIn)
    {
        if (signedIn && !hasInitialSyncCompleted && !isAwaitingUserChoice)
        {
            StartCoroutine(BeginInitialCloudSyncWhenReady());
        }
    }

    private IEnumerator BeginInitialCloudSyncWhenReady()
    {
        while (!ServiceLocator.Instance.IsRegistered<PlayerProgressManager>())
        {
            yield return null;
        }

        SyncFromCloud();
    }

    private IEnumerator PeriodicCloudSaveRoutine()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(15f, periodicSaveIntervalSeconds));

            if (GPGSManager.Instance != null &&
                GPGSManager.Instance.IsSignedIn &&
                hasInitialSyncCompleted &&
                !isAwaitingUserChoice &&
                !isBusy &&
                isDirty)
            {
                SaveToCloudNow();
            }
        }
    }

    public void SyncFromCloud()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (GPGSManager.Instance == null || !GPGSManager.Instance.IsSignedIn) return;
        if (isBusy || isAwaitingUserChoice) return;

        ISavedGameClient savedGameClient = PlayGamesPlatform.Instance.SavedGame;
        if (savedGameClient == null)
        {
            Debug.LogWarning("[CloudSaveManager] SavedGameClient is unavailable.");
            return;
        }

        isBusy = true;
        savedGameClient.OpenWithAutomaticConflictResolution(
            CloudFileName,
            DataSource.ReadCacheOrNetwork,
            ConflictResolutionStrategy.UseMostRecentlySaved,
            (status, metadata) =>
            {
                if (status != SavedGameRequestStatus.Success || metadata == null)
                {
                    isBusy = false;
                    Debug.LogWarning($"[CloudSaveManager] Failed to open cloud save for sync: {status}");
                    return;
                }

                savedGameClient.ReadBinaryData(metadata, (readStatus, dataBytes) =>
                {
                    isBusy = false;

                    if (readStatus != SavedGameRequestStatus.Success)
                    {
                        Debug.LogWarning($"[CloudSaveManager] Failed to read cloud save data: {readStatus}");
                        return;
                    }

                    ProcessCloudSnapshot(dataBytes, metadata);
                });
            });
#else
        Debug.Log("[CloudSaveManager] SyncFromCloud skipped (requires Android device signed in to GPGS).");
#endif
    }

    public void SaveToCloudNow()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (GPGSManager.Instance == null || !GPGSManager.Instance.IsSignedIn) return;
        if (isBusy || isAwaitingUserChoice) return;
        if (!ServiceLocator.Instance.IsRegistered<PlayerProgressManager>()) return;

        ISavedGameClient savedGameClient = PlayGamesPlatform.Instance.SavedGame;
        if (savedGameClient == null) return;

        isBusy = true;
        savedGameClient.OpenWithAutomaticConflictResolution(
            CloudFileName,
            DataSource.ReadCacheOrNetwork,
            ConflictResolutionStrategy.UseMostRecentlySaved,
            (status, metadata) =>
            {
                if (status != SavedGameRequestStatus.Success || metadata == null)
                {
                    isBusy = false;
                    Debug.LogWarning($"[CloudSaveManager] Failed to open cloud save for writing: {status}");
                    return;
                }

                savedGameClient.ReadBinaryData(metadata, (readStatus, existingBytes) =>
                {
                    if (readStatus == SavedGameRequestStatus.Success && existingBytes != null && existingBytes.Length > 0)
                    {
                        PlayerSaveData remoteData = DeserializeSaveData(existingBytes);
                        if (remoteData != null && ShouldPromptForExternalConflict(remoteData))
                        {
                            isBusy = false;
                            PresentConflictPopup(remoteData);
                            return;
                        }
                    }

                    CommitLocalSaveToMetadata(savedGameClient, metadata);
                });
            });
#else
        Debug.Log("[CloudSaveManager] SaveToCloudNow skipped (requires Android device signed in to GPGS).");
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private void ProcessCloudSnapshot(byte[] dataBytes, ISavedGameMetadata metadata)
    {
        if (!ServiceLocator.Instance.IsRegistered<PlayerProgressManager>()) return;
        PlayerProgressManager progressManager = ServiceLocator.Instance.Get<PlayerProgressManager>();

        if (dataBytes == null || dataBytes.Length == 0)
        {
            hasInitialSyncCompleted = true;
            isDirty = true;
            SaveToCloudNow();
            return;
        }

        PlayerSaveData cloudData = DeserializeSaveData(dataBytes);
        if (cloudData == null)
        {
            hasInitialSyncCompleted = true;
            isDirty = true;
            SaveToCloudNow();
            return;
        }

        if (ShouldPromptForExternalConflict(cloudData))
        {
            PresentConflictPopup(cloudData);
            return;
        }

        if (!string.IsNullOrEmpty(cloudData.saveRevisionId))
        {
            PlayerPrefs.SetString(LastSyncedRevisionKey, cloudData.saveRevisionId);
            PlayerPrefs.SetString(ResolvedConflictRevisionKey, cloudData.saveRevisionId);
            PlayerPrefs.Save();
        }

        hasInitialSyncCompleted = true;
        Debug.Log("[CloudSaveManager] Cloud save is in sync with local progress.");
    }

    private void CommitLocalSaveToMetadata(ISavedGameClient savedGameClient, ISavedGameMetadata openMetadata)
    {
        PlayerProgressManager progressManager = ServiceLocator.Instance.Get<PlayerProgressManager>();
        string newRevisionId = Guid.NewGuid().ToString("N");
        PlayerSaveData localData = progressManager.ExportSaveData(newRevisionId);

        string json = JsonUtility.ToJson(localData);
        byte[] bytes = Encoding.UTF8.GetBytes(json);

        SavedGameMetadataUpdate update = new SavedGameMetadataUpdate.Builder()
            .WithUpdatedDescription($"Coins: {localData.coins} | Level: {localData.highestUnlockedLevel}")
            .WithUpdatedPlayedTime(TimeSpan.FromSeconds(Time.realtimeSinceStartup))
            .Build();

        savedGameClient.CommitUpdate(openMetadata, update, bytes, (commitStatus, committedMeta) =>
        {
            isBusy = false;

            if (commitStatus == SavedGameRequestStatus.Success)
            {
                PlayerPrefs.SetString(LastSyncedRevisionKey, newRevisionId);
                PlayerPrefs.Save();
                isDirty = false;
                Debug.Log($"[CloudSaveManager] Cloud save committed (rev {newRevisionId}).");
            }
            else
            {
                Debug.LogWarning($"[CloudSaveManager] Failed to commit cloud save: {commitStatus}");
            }
        });
    }
#endif

    private bool ShouldPromptForExternalConflict(PlayerSaveData cloudData)
    {
        if (cloudData == null) return false;
        if (!ServiceLocator.Instance.IsRegistered<PlayerProgressManager>()) return false;

        string lastSyncedRev = PlayerPrefs.GetString(LastSyncedRevisionKey, string.Empty);
        string resolvedRev = PlayerPrefs.GetString(ResolvedConflictRevisionKey, string.Empty);

        if (!string.IsNullOrEmpty(cloudData.saveRevisionId) &&
            (cloudData.saveRevisionId == lastSyncedRev || cloudData.saveRevisionId == resolvedRev))
        {
            return false;
        }

        PlayerProgressManager progressManager = ServiceLocator.Instance.Get<PlayerProgressManager>();
        PlayerSaveData localData = progressManager.ExportSaveData();
        return !PlayerProgressManager.AreGameplayDataEqual(localData, cloudData);
    }

    private void PresentConflictPopup(PlayerSaveData cloudData)
    {
        if (!ServiceLocator.Instance.IsRegistered<PlayerProgressManager>()) return;
        PlayerProgressManager progressManager = ServiceLocator.Instance.Get<PlayerProgressManager>();
        PlayerSaveData localData = progressManager.ExportSaveData();

        isAwaitingUserChoice = true;
        progressManager.FormatSaveComparison(localData, cloudData, out string localSummary, out string cloudSummary, out string diffHighlights);

        conflictPopupUI.Show(
            localSummary,
            cloudSummary,
            diffHighlights,
            chooseLocalCallback: () =>
            {
                if (!string.IsNullOrEmpty(cloudData.saveRevisionId))
                {
                    PlayerPrefs.SetString(ResolvedConflictRevisionKey, cloudData.saveRevisionId);
                    PlayerPrefs.Save();
                }

                isAwaitingUserChoice = false;
                hasInitialSyncCompleted = true;
                isDirty = true;
                Debug.Log("[CloudSaveManager] User chose Local Save; uploading to cloud.");
                SaveToCloudNow();
            },
            chooseCloudCallback: () =>
            {
                progressManager.ImportSaveData(cloudData);

                if (!string.IsNullOrEmpty(cloudData.saveRevisionId))
                {
                    PlayerPrefs.SetString(ResolvedConflictRevisionKey, cloudData.saveRevisionId);
                    PlayerPrefs.SetString(LastSyncedRevisionKey, cloudData.saveRevisionId);
                    PlayerPrefs.Save();
                }

                isDirty = false;
                isAwaitingUserChoice = false;
                hasInitialSyncCompleted = true;
                Debug.Log("[CloudSaveManager] User chose Cloud Save; local progress updated.");
            });
    }

    private static PlayerSaveData DeserializeSaveData(byte[] bytes)
    {
        try
        {
            string json = Encoding.UTF8.GetString(bytes);
            if (string.IsNullOrWhiteSpace(json)) return null;
            return JsonUtility.FromJson<PlayerSaveData>(json);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[CloudSaveManager] Could not parse cloud save JSON: {ex.Message}");
            return null;
        }
    }

    [ContextMenu("Simulate External Cloud Save Conflict")]
    private void SimulateExternalConflictInEditor()
    {
        if (!ServiceLocator.Instance.IsRegistered<PlayerProgressManager>())
        {
            Debug.LogWarning("[CloudSaveManager] PlayerProgressManager not found.");
            return;
        }

        PlayerSaveData sampleCloud = ServiceLocator.Instance.Get<PlayerProgressManager>().ExportSaveData("simulated_cloud_rev_" + Guid.NewGuid().ToString("N"));
        sampleCloud.coins += 25;
        sampleCloud.highestUnlockedLevel = Mathf.Max(sampleCloud.highestUnlockedLevel, 3);
        sampleCloud.lastModifiedUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        PresentConflictPopup(sampleCloud);
    }
}