#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class BuildPrologue
{
    const string SourceScene = "Assets/_Project/Scenes/Test_Level.unity";
    const string TargetScene = "Assets/_Project/Scenes/Prologue.unity";
    const string TilePath = "Assets/_Project/Art/Tiles/Square_Ground.asset";

    [MenuItem("Tools/Setup/Build Prologue Level")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // Сцена Prologue создаётся как копия Test_Level (игроки и камера уже настроены)
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TargetScene) == null)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SourceScene) == null)
            {
                Debug.LogError("[Prologue] Не найдена сцена " + SourceScene);
                return;
            }
            if (!AssetDatabase.CopyAsset(SourceScene, TargetScene))
            {
                Debug.LogError("[Prologue] Не удалось скопировать сцену.");
                return;
            }
            AssetDatabase.Refresh();
        }

        var scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);

        var p1 = GameObject.Find("Player");
        var p2 = GameObject.Find("Player2");
        var groundGo = GameObject.Find("Ground");
        if (p1 == null || p2 == null || groundGo == null)
        {
            Debug.LogError("[Prologue] Нужны объекты Player, Player2 и Ground. Сначала выполни Tools → Setup → Add Combat And Player 2.");
            return;
        }

        var tile = AssetDatabase.LoadAssetAtPath<TileBase>(TilePath);
        if (tile == null)
        {
            Debug.LogError("[Prologue] Не найдена плитка " + TilePath);
            return;
        }
        Sprite sprite = p1.GetComponent<SpriteRenderer>().sprite;

        // Убираем старое: тестовых врагов и прошлую версию пролога
        foreach (var n in new[] { "Dummy", "Walker", "PrologueLevel" })
        {
            GameObject old;
            while ((old = GameObject.Find(n)) != null) Object.DestroyImmediate(old);
        }

        // Игроки: старт и закрытый рывок
        p1.transform.position = new Vector3(2f, 1f, 0f);
        p2.transform.position = new Vector3(0.5f, 1f, 0f);
        LockDash(p1);
        LockDash(p2);

        // Земля
        var tm = groundGo.GetComponent<Tilemap>();
        tm.ClearAllTiles();
        tm.color = new Color(0.55f, 0.6f, 0.7f);

        Fill(tm, tile, -4, -3, -3, 12);   // левая стена
        Fill(tm, tile, -2, 34, -3, -1);   // зона 1-2: пол
        Fill(tm, tile, 23, 24, 0, 1);     // блок высотой 2 (первый прыжок)
        // яма 1: x 35..37
        Fill(tm, tile, 38, 43, -3, -1);
        // яма 2: x 44..47
        Fill(tm, tile, 48, 58, -3, -1);
        Fill(tm, tile, 56, 58, 0, 1);     // ступенька на плато
        Fill(tm, tile, 59, 100, -3, 3);   // плато (верх на y = 4): арена и рывок
        // яма 3: x 101..109 (только рывком)
        Fill(tm, tile, 110, 130, -3, 3);  // финальная платформа
        Fill(tm, tile, 131, 132, -3, 12); // правая стена
        tm.CompressBounds();

        // Всё остальное складываем в один корневой объект
        var root = new GameObject("PrologueLevel").transform;

        // Пропасти
        MakeKillZone(root, 35, 37);
        MakeKillZone(root, 44, 47);
        MakeKillZone(root, 101, 109);

        // Чекпоинты (x, y возрождения)
        MakeCheckpoint(root, 0, 33f, 1.2f);
        MakeCheckpoint(root, 1, 54f, 1.2f);
        MakeCheckpoint(root, 2, 92f, 5.2f);
        MakeCheckpoint(root, 3, 99.5f, 5.2f);

        // Арена: два врага и ворота
        var w1 = CreateWalker("Walker_1", root, new Vector3(68f, 4.6f, 0f), sprite);
        var w2 = CreateWalker("Walker_2", root, new Vector3(78f, 4.6f, 0f), sprite);

        var gate = MakeBox("ArenaGate", root, new Vector3(89f, 8f, 0f), new Vector3(2f, 8f, 1f),
            new Color(1f, 0.55f, 0.1f), sprite, 6);
        gate.AddComponent<BoxCollider2D>();
        gate.layer = LayerMask.NameToLayer("Ground");
        var ag = gate.AddComponent<ArenaGate>();
        ag.enemies.Add(w1.GetComponent<Health>());
        ag.enemies.Add(w2.GetComponent<Health>());

        // Предмет-способность: рывок
        var pickup = MakeBox("DashPickup", root, new Vector3(96.5f, 5.5f, 0f), new Vector3(0.8f, 0.8f, 1f),
            new Color(1f, 0.9f, 0.2f), sprite, 6);
        pickup.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
        var pc = pickup.AddComponent<BoxCollider2D>();
        pc.isTrigger = true;
        pickup.AddComponent<AbilityPickup>();

        // Выход из пролога
        var exit = MakeTrigger("LevelExit", root, new Vector3(127f, 7f, 0f), new Vector2(2f, 8f));
        exit.AddComponent<LevelExit>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Prologue] Уровень собран и сохранён: " + TargetScene + ". Нажми Play.");
    }

    static void LockDash(GameObject go)
    {
        var pc = go.GetComponent<PlayerController>();
        if (pc == null) return;
        pc.dashUnlocked = false;
        EditorUtility.SetDirty(pc);
    }

    static void Fill(Tilemap tm, TileBase tile, int x0, int x1, int y0, int y1)
    {
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
                tm.SetTile(new Vector3Int(x, y, 0), tile);
    }

    static GameObject MakeBox(string name, Transform parent, Vector3 pos, Vector3 scale, Color color, Sprite sprite, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = pos;
        go.transform.localScale = scale;
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.color = color;
        r.sortingOrder = order;
        return go;
    }

    static GameObject MakeTrigger(string name, Transform parent, Vector3 pos, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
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

    static void MakeCheckpoint(Transform parent, int order, float x, float y)
    {
        var go = MakeTrigger("Checkpoint_" + order, parent, new Vector3(x, y, 0f), new Vector2(1.5f, 12f));
        go.AddComponent<Checkpoint>().order = order;
    }

    static GameObject CreateWalker(string name, Transform parent, Vector3 pos, Sprite sprite)
    {
        var go = MakeBox(name, parent, pos, Vector3.one, new Color(0.7f, 0.3f, 0.9f), sprite, 5);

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
}
#endif
