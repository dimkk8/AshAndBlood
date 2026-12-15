using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Текущая игровая сессия: какой слот открыт и что в нём сохранено
public static class GameSession
{
    public const string FirstScene = "Prologue";
    public const string MenuScene = "MainMenu";

    public static SaveData Data { get; private set; }
    public static bool Active { get { return Data != null; } }

    // true, если в загруженной сцене нужно расставить игроков по сохранённым позициям
    public static bool RestorePending { get; set; }

    public static bool NewGame(int slot, string displayName, out string error)
    {
        error = null;
        if (!Application.CanStreamedLevelBeLoaded(FirstScene))
        {
            error = "Сцена «" + FirstScene + "» не найдена в Build Settings. Запусти Tools → Setup → Build Main Menu.";
            return false;
        }

        var data = new SaveData
        {
            slot = slot,
            displayName = string.IsNullOrEmpty(displayName) ? "НОВАЯ ИГРА" : displayName,
            sessionId = SaveSystem.NewSessionId(),
            sceneName = FirstScene,
            lastSavedUtcTicks = DateTime.UtcNow.Ticks
        };
        if (!SaveSystem.Save(data))
        {
            error = "Не удалось записать сохранение на диск.";
            return false;
        }

        Data = data;
        GameProgress.DashUnlocked = false;
        RestorePending = false;
        SceneManager.LoadScene(FirstScene);
        return true;
    }

    public static bool Continue(int slot, out string error)
    {
        error = null;
        var data = SaveSystem.Load(slot);
        if (data == null)
        {
            error = "Не удалось прочитать сохранение.";
            return false;
        }

        string scene = string.IsNullOrEmpty(data.sceneName) ? FirstScene : data.sceneName;
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            error = "Сцена «" + scene + "» не найдена в Build Settings.";
            return false;
        }

        Data = data;
        GameProgress.DashUnlocked = data.dashUnlocked;
        RestorePending = true;
        SceneManager.LoadScene(scene);
        return true;
    }

    public static void EndSession()
    {
        Data = null;
        RestorePending = false;
    }

    public static string SceneDisplayName(string sceneName)
    {
        switch (sceneName)
        {
            case "Prologue": return "Пролог";
            default: return string.IsNullOrEmpty(sceneName) ? "—" : sceneName;
        }
    }
}

// Пользовательские настройки (хранятся в PlayerPrefs)
public static class GameSettings
{
    const string VolumeKey = "settings.volume";
    const string FullscreenKey = "settings.fullscreen";

    // Громкость от 0 до 10
    public static int Volume = 8;
    public static bool Fullscreen = true;

    public static void Load()
    {
        Volume = Mathf.Clamp(PlayerPrefs.GetInt(VolumeKey, 8), 0, 10);
        Fullscreen = PlayerPrefs.GetInt(FullscreenKey, 1) == 1;
    }

    public static void Save()
    {
        PlayerPrefs.SetInt(VolumeKey, Volume);
        PlayerPrefs.SetInt(FullscreenKey, Fullscreen ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void Apply()
    {
        AudioListener.volume = Volume / 10f;
        Screen.fullScreen = Fullscreen;
    }
}

// Сам добавляет GameSessionRunner и PauseMenu в каждую игровую сцену
public static class GameSessionBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        GameSettings.Load();
        GameSettings.Apply();
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureRunner(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureRunner(scene);
    }

    static void EnsureRunner(Scene scene)
    {
        if (scene.name == GameSession.MenuScene) return;
        if (UnityEngine.Object.FindFirstObjectByType<GameSessionRunner>() != null) return;

        var go = new GameObject("GameSessionRunner");
        go.AddComponent<GameSessionRunner>();
        go.AddComponent<PauseMenu>();
    }
}
