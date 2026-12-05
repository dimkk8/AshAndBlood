#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SetupCombat
{
    [MenuItem("Tools/Setup/Add Combat And Player 2")]
    public static void Run()
    {
        var p1 = GameObject.Find("Player");
        if (p1 == null)
        {
            Debug.LogError("[Setup] Объект Player не найден. Открой сцену Test_Level.");
            return;
        }

        var pc1 = p1.GetComponent<PlayerController>();
        if (pc1 == null)
        {
            Debug.LogError("[Setup] На Player нет PlayerController.");
            return;
        }

        // Игрок 1
        pc1.scheme = ControlScheme.Player1;
        EditorUtility.SetDirty(pc1);
        ConfigurePlayer(p1);

        // Игрок 2 (копия игрока 1)
        if (GameObject.Find("Player2") == null)
        {
            var p2 = Object.Instantiate(p1);
            p2.name = "Player2";
            p2.transform.position = p1.transform.position + new Vector3(2f, 0f, 0f);
            var pc2 = p2.GetComponent<PlayerController>();
            pc2.scheme = ControlScheme.Player2;
            EditorUtility.SetDirty(pc2);
            var sr2 = p2.GetComponent<SpriteRenderer>();
            sr2.color = new Color(0.4f, 1f, 0.4f);
            EditorUtility.SetDirty(sr2);
        }

        // Враги
        Sprite sprite = p1.GetComponent<SpriteRenderer>().sprite;
        CreateEnemy("Dummy", new Vector3(6f, 1f, 0f), new Vector3(1f, 1.6f, 1f),
            new Color(0.9f, 0.3f, 0.3f), 8, 50f, false, sprite);
        CreateEnemy("Walker", new Vector3(-9f, 1f, 0f), new Vector3(1f, 1f, 1f),
            new Color(0.7f, 0.3f, 0.9f), 3, 5f, true, sprite);

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Setup] Готово: бой, Player2, Dummy и Walker добавлены. Нажми Play.");
    }

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    static void ConfigurePlayer(GameObject go)
    {
        var h = GetOrAdd<Health>(go);
        h.team = Team.Player;
        h.maxHealth = 5;
        h.invulnerabilityTime = 1f;
        h.stunTime = 0.25f;
        EditorUtility.SetDirty(h);
        GetOrAdd<PlayerCombat>(go);
    }

    static void CreateEnemy(string name, Vector3 pos, Vector3 scale, Color color, int hp, float mass, bool walker, Sprite sprite)
    {
        if (GameObject.Find(name) != null) return;

        var go = new GameObject(name);
        go.transform.position = pos;
        go.transform.localScale = scale;

        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.color = color;
        r.sortingOrder = 5;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 4f;
        rb.mass = mass;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        go.AddComponent<BoxCollider2D>();

        var h = go.AddComponent<Health>();
        h.team = Team.Enemy;
        h.maxHealth = hp;
        h.invulnerabilityTime = 0.1f;

        if (walker)
        {
            go.AddComponent<EnemyWalker>();
            go.AddComponent<ContactDamage>();
        }
    }
}
#endif
