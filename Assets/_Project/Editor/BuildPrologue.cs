#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Собирает сцену Prologue с нуля (без копирования других сцен и без Tilemap):
// земля из блоков, игроки из префабов, декор, фон, враги, ворота, предмет рывка и выход.
public static class BuildPrologue
{
    const string ScenePath = "Assets/_Project/Scenes/Prologue.unity";
    const string SquarePath = "Assets/_Project/Art/Square.png";
    const string PrefabFolder = "Assets/_Project/Prefabs";

    [MenuItem("Tools/Setup/Build Prologue Level")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string previousScene = EditorSceneManager.GetActiveScene().path;

        EnsureFolder("Assets/_Project/Scenes");
        EnsureFolder("Assets/_Project/Art");
        EnsureFolder(PrefabFolder);
        EnsureLayer("Ground");

        Sprite square = EnsureSquareSprite();
        // Если положить свою картинку в Resources/Game/ground, блоки возьмут её; иначе плоский цвет
        Sprite groundSprite = Resources.Load<Sprite>("Game/ground");

        GameObject p1Prefab = CreatePlayerPrefab("Player", ControlScheme.Player1, new Color(1f, 0.55f, 0.1f), square);
        GameObject p2Prefab = CreatePlayerPrefab("Player2", ControlScheme.Player2, new Color(0.4f, 1f, 0.4f), square);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Камера
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 9f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.04f, 0.07f, 0.10f);
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(2f, 4f, -10f);
        camGo.AddComponent<CameraController>();

        // Игроки (из префабов)
        var p1 = (GameObject)PrefabUtility.InstantiatePrefab(p1Prefab);
        p1.transform.position = new Vector3(2f, 1f, 0f);
        var p2 = (GameObject)PrefabUtility.InstantiatePrefab(p2Prefab);
        p2.transform.position = new Vector3(0.5f, 1f, 0f);

        // Фон
        var vis = new GameObject("PrologueVisuals");
        var bg = vis.AddComponent<ParallaxBackground>();
        bg.levelMinX = -4f;
        bg.levelMaxX = 132f;

        // Земля из блоков: имя, центр X, центр Y, ширина, высота
        var terrain = new GameObject("Terrain").transform;
        CreateBlock("Wall_Left",   terrain, -3f,    5f,    2f,  16f, groundSprite);
        CreateBlock("Floor_1",     terrain, 16.5f, -1.5f, 37f,   3f, groundSprite);
        CreateBlock("Step_Jump",   terrain, 24f,    1f,    2f,   2f, groundSprite);
        CreateBlock("Floor_2",     terrain, 41f,   -1.5f,  6f,   3f, groundSprite);
        CreateBlock("Floor_3",     terrain, 53.5f, -1.5f, 11f,   3f, groundSprite);
        CreateBlock("Step_Up",     terrain, 57.5f,  1f,    3f,   2f, groundSprite);
        CreateBlock("Plateau",     terrain, 80f,    0.5f, 42f,   7f, groundSprite);
        CreateBlock("Platform_End", terrain, 120.5f, 0.5f, 21f,  7f, groundSprite);
        CreateBlock("Wall_Right",  terrain, 132f,   5f,    2f,  16f, groundSprite);

        // Пропасти: яма 1 (x 35..38), яма 2 (x 44..48), яма 3 (x 101..110, только рывком)
        var hazards = new GameObject("Hazards").transform;
        MakeKillZone(hazards, 35, 37);
        MakeKillZone(hazards, 44, 47);
        MakeKillZone(hazards, 101, 109);
        // Страховка: если что-то пойдёт не так и игрок провалится, он вернётся на безопасную точку
        var voidZone = MakeTrigger("KillZone_Void", hazards, new Vector3(64f, -20f, 0f), new Vector2(170f, 4f));
        voidZone.AddComponent<KillZone>();

        // Игровые объекты
        var level = new GameObject("PrologueLevel").transform;

        var w1 = CreateWalker("Walker_1", level, new Vector3(68f, 4.6f, 0f), square);
        var w2 = CreateWalker("Walker_2", level, new Vector3(78f, 4.6f, 0f), square);

        var gate = MakeBox("ArenaGate", level, new Vector3(89f, 8f, 0f), new Vector3(2f, 8f, 1f),
            new Color(1f, 0.55f, 0.1f), square, 6);
        gate.AddComponent<BoxCollider2D>();
        gate.layer = LayerMask.NameToLayer("Ground");
        var ag = gate.AddComponent<ArenaGate>();
        ag.enemies.Add(w1.GetComponent<Health>());
        ag.enemies.Add(w2.GetComponent<Health>());

        var pickup = MakeBox("DashPickup", level, new Vector3(96.5f, 5.5f, 0f), new Vector3(0.8f, 0.8f, 1f),
            new Color(1f, 0.9f, 0.2f), square, 6);
        pickup.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
        var pc = pickup.AddComponent<BoxCollider2D>();
        pc.isTrigger = true;
        pickup.AddComponent<AbilityPickup>();

        var exit = MakeTrigger("LevelExit", level, new Vector3(127f, 7f, 0f), new Vector2(2f, 8f));
        exit.AddComponent<LevelExit>();

        ReportTerrain();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureInBuildSettings(ScenePath);
        AssetDatabase.SaveAssets();

        if (!string.IsNullOrEmpty(previousScene) && previousScene != ScenePath
            && AssetDatabase.LoadAssetAtPath<SceneAsset>(previousScene) != null)
        {
            SceneRepair.RestoreScene(previousScene);
        }

        Debug.Log("[Prologue] Уровень собран с нуля: " + ScenePath + ". Открой сцену Prologue или запусти игру из меню.");
    }

    // ---------- Земля ----------

    static GameObject CreateBlock(string blockName, Transform parent, float cx, float cy, float w, float h, Sprite ground)
    {
        var go = new GameObject(blockName);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(cx, cy, 0f);
        go.layer = LayerMask.NameToLayer("Ground");

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ground;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
        sr.size = new Vector2(w, h);
        sr.sortingOrder = 0;

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(w, h);
        col.autoTiling = true;

        // Компонент добавляется последним: он проверяет, что картинка и коллизия на месте
        go.AddComponent<LevelBlock>();
        return go;
    }

    static void ReportTerrain()
    {
        var blocks = Object.FindObjectsByType<LevelBlock>(FindObjectsSortMode.None);
        int bad = 0;
        foreach (var b in blocks)
        {
            var sr = b.GetComponent<SpriteRenderer>();
            var col = b.GetComponent<BoxCollider2D>();
            if (sr == null || sr.sprite == null || col == null || !col.enabled)
            {
                bad++;
                Debug.LogWarning("[Prologue] Проблемный блок земли: " + b.name);
            }
        }
        Debug.Log("[Prologue] Блоков земли: " + blocks.Length + (bad == 0 ? ", у всех есть картинка и коллизия." : ", проблемных: " + bad));
    }

    // ---------- Игровые объекты ----------

    static GameObject MakeBox(string objName, Transform parent, Vector3 pos, Vector3 scale, Color color, Sprite sprite, int order)
    {
        var go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.color = color;
        r.sortingOrder = order;
        return go;
    }

    static GameObject MakeTrigger(string objName, Transform parent, Vector3 pos, Vector2 size)
    {
        var go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var c = go.AddComponent<BoxCollider2D>();
        c.isTrigger = true;
        c.size = size;
        return go;
    }

    static void MakeKillZone(Transform parent, int x0, int x1)
    {
        float cx = (x0 + x1 + 1) * 0.5f;
        float width = (x1 - x0 + 1) + 6f;
        var go = MakeTrigger("KillZone_" + x0, parent, new Vector3(cx, -8f, 0f), new Vector2(width, 2f));
        go.AddComponent<KillZone>();
    }

    static GameObject CreateWalker(string objName, Transform parent, Vector3 pos, Sprite sprite)
    {
        var go = MakeBox(objName, parent, pos, Vector3.one, new Color(0.7f, 0.3f, 0.9f), sprite, 5);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 4f;
        rb.mass = 5f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        go.AddComponent<BoxCollider2D>();

        var h = go.AddComponent<Health>();
        h.team = Team.Enemy;
        h.maxHealth = 3;
        h.invulnerabilityTime = 0.1f;

        go.AddComponent<EnemyWalker>();
        go.AddComponent<ContactDamage>();
        return go;
    }

    // ---------- Игроки ----------

    static GameObject CreatePlayerPrefab(string playerName, ControlScheme scheme, Color color, Sprite sprite)
    {
        var go = new GameObject(playerName);
        go.transform.localScale = new Vector3(0.8f, 1.6f, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = 10;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.freezeRotation = true;

        go.AddComponent<BoxCollider2D>();

        var pc = go.AddComponent<PlayerController>();
        pc.scheme = scheme;
        pc.dashUnlocked = false;

        var h = go.AddComponent<Health>();
        h.team = Team.Player;
        h.maxHealth = 5;
        h.invulnerabilityTime = 1f;
        h.stunTime = 0.25f;

        go.AddComponent<PlayerCombat>();

        string path = PrefabFolder + "/" + playerName + ".prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ---------- Служебное ----------

    static Sprite EnsureSquareSprite()
    {
        string full = Path.GetFullPath(SquarePath);
        if (!File.Exists(full))
        {
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            var px = new Color32[32 * 32];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            File.WriteAllBytes(full, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(SquarePath);
        }

        var imp = AssetImporter.GetAtPath(SquarePath) as TextureImporter;
        if (imp != null && (imp.textureType != TextureImporterType.Sprite || imp.spriteImportMode != SpriteImportMode.Single))
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 32;
            imp.filterMode = FilterMode.Point;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(SquarePath);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static void EnsureLayer(string layerName)
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tagManager.FindProperty("layers");
        for (int i = 6; i < layers.arraySize; i++)
            if (layers.GetArrayElementAtIndex(i).stringValue == layerName) return;
        for (int i = 6; i < layers.arraySize; i++)
        {
            var el = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(el.stringValue))
            {
                el.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                return;
            }
        }
        Debug.LogError("[Prologue] Нет свободных слоёв для " + layerName);
    }

    static void EnsureInBuildSettings(string path)
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var s in list) if (s.path == path) return;
        list.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
#endif
