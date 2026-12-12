using UnityEngine;

public static class Bootstrapper
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize()
    {
        Debug.Log("Initialized bootstrapper");

        Screen.orientation = ScreenOrientation.Portrait;
        Screen.autorotateToPortrait = true;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = false;
        Screen.autorotateToLandscapeRight = false;

        ServiceLocator sl = ServiceLocator.Get();

        sl.RegisterAsMonobehaviour<GPGSManager>();
        sl.RegisterAsMonobehaviour<FacebookManager>();
        sl.RegisterAsMonobehaviour<LoggerTest>();
        sl.RegisterAsMonobehaviour<EventBus>();
        sl.RegisterAsMonobehaviour<SceneLoader>();
        sl.RegisterAsMonobehaviour<CloudSaveManager>();
    }
}
