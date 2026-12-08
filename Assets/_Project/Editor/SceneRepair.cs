#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SceneRepair
{
    [MenuItem("Tools/Setup/Repair Camera")]
    public static void RepairCameraMenu()
    {
        if (!FixCamera()) return;
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Repair] Камера восстановлена, сцена сохранена: " + scene.name);
    }

    // Приводит камеру в сцене в рабочее состояние:
    // одна главная камера, один CameraController, без битых скриптов и устаревших ссылок на цели
    public static bool FixCamera()
    {
        Camera[] cams = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        Camera main = null;
        foreach (var c in cams)
        {
            if (c.CompareTag("MainCamera")) { main = c; break; }
        }
        if (main == null && cams.Length > 0) main = cams[0];

        GameObject go;
        if (main == null)
        {
            go = new GameObject("Main Camera");
            main = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
        }
        else
        {
            go = main.gameObject;
        }

        // Лишние камеры с именем Main Camera убираем
        foreach (var c in cams)
        {
            if (c != null && c != main && c.gameObject.name == "Main Camera")
                Object.DestroyImmediate(c.gameObject);
        }

        go.SetActive(true);
        go.tag = "MainCamera";
        main.enabled = true;
        main.orthographic = true;
        go.transform.position = new Vector3(0f, 3f, -10f);
        go.transform.rotation = Quaternion.identity;

        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);

        // PlayerLeash добавляется во время игры сам, в сцене его хранить не нужно
        foreach (var leash in go.GetComponents<PlayerLeash>())
            Object.DestroyImmediate(leash);

        var controllers = go.GetComponents<CameraController>();
        CameraController cc;
        if (controllers.Length == 0)
        {
            cc = go.AddComponent<CameraController>();
        }
        else
        {
            cc = controllers[0];
            for (int i = 1; i < controllers.Length; i++) Object.DestroyImmediate(controllers[i]);
        }

        // Очищаем старый список целей: игроков камера найдёт сама
        var so = new SerializedObject(cc);
        var targets = so.FindProperty("targets");
        if (targets != null)
        {
            targets.ClearArray();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorUtility.SetDirty(go);
        EditorSceneManager.MarkSceneDirty(go.scene);
        return true;
    }

    // Возвращает пользователя в ту сцену, которая была открыта до сборки
    public static void RestoreScene(string path)
    {
        if (string.IsNullOrEmpty(path)) return;
        if (EditorSceneManager.GetActiveScene().path == path) return;
        EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
    }
}
#endif
