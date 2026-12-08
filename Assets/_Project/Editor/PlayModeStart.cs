#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Переключатель: всегда запускать Play с главного меню, независимо от открытой сцены
public static class PlayModeStart
{
    const string MenuPath = "Assets/_Project/Scenes/MainMenu.unity";
    const string ToggleItem = "Tools/Setup/Always Start Play From Main Menu";

    [MenuItem(ToggleItem)]
    static void Toggle()
    {
        if (EditorSceneManager.playModeStartScene == null)
        {
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuPath);
            if (scene == null)
            {
                Debug.LogError("[PlayMode] Сцена MainMenu не найдена. Сначала запусти Tools → Setup → Build Main Menu.");
                return;
            }
            EditorSceneManager.playModeStartScene = scene;
            Debug.Log("[PlayMode] Теперь Play всегда стартует с главного меню.");
        }
        else
        {
            EditorSceneManager.playModeStartScene = null;
            Debug.Log("[PlayMode] Теперь Play запускает ту сцену, которая открыта.");
        }
    }

    [MenuItem(ToggleItem, true)]
    static bool ToggleValidate()
    {
        Menu.SetChecked(ToggleItem, EditorSceneManager.playModeStartScene != null);
        return true;
    }
}
#endif
