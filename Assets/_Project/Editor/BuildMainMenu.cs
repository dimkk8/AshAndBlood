#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Создаёт сцену главного меню и настраивает Build Settings. Картинок не рисует:
// свои картинки кладутся в Assets/_Project/Resources/Menu (см. MenuBackground).
public static class BuildMainMenu
{
    const string MenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
    const string PrologueScenePath = "Assets/_Project/Scenes/Prologue.unity";
    const string HubScenePath = "Assets/_Project/Scenes/Hub.unity";

    [MenuItem("Tools/Setup/Build Main Menu")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string previousScene = EditorSceneManager.GetActiveScene().path;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(0f, 0f, -10f);

        var menu = new GameObject("MainMenu");
        menu.AddComponent<MainMenuController>();

        EditorSceneManager.SaveScene(scene, MenuScenePath);

        // Build Settings: MainMenu первая, дальше остальные сцены (хаб убираем)
        var list = new List<EditorBuildSettingsScene>();
        list.Add(new EditorBuildSettingsScene(MenuScenePath, true));
        foreach (var s in EditorBuildSettings.scenes)
        {
            if (s.path == MenuScenePath || s.path == HubScenePath) continue;
            list.Add(s);
        }
        bool hasPrologue = false;
        foreach (var s in list) if (s.path == PrologueScenePath) hasPrologue = true;
        if (!hasPrologue && AssetDatabase.LoadAssetAtPath<SceneAsset>(PrologueScenePath) != null)
            list.Add(new EditorBuildSettingsScene(PrologueScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(HubScenePath) != null)
            AssetDatabase.DeleteAsset(HubScenePath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (!string.IsNullOrEmpty(previousScene) && previousScene != HubScenePath
            && AssetDatabase.LoadAssetAtPath<SceneAsset>(previousScene) != null)
        {
            SceneRepair.RestoreScene(previousScene);
        }

        Debug.Log("[Menu] Главное меню собрано: " + MenuScenePath + ".");
    }
}
#endif
