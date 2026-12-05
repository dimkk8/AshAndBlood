#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class SetupTestLevel
{
    const string Root = "Assets/_Project";
    const string ScenePath = Root + "/Scenes/Test_Level.unity";

    [MenuItem("Tools/Setup/Build Test Level")]
    public static void Build()
    {
        // 1. Папки
        foreach (var f in new[] { "Scenes", "Scripts", "Prefabs", "Art", "Art/Tiles", "Settings" })
            EnsureFolder(Root + "/" + f);

        // 2. Слой Ground
        EnsureLayer("Ground");

        // 3. Спрайт-квадрат и плитка
        Sprite square = CreateSquareSprite(Root + "/Art/Square.png");
        var tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = square;
        tile.colliderType = Tile.ColliderType.Grid;
        string tilePath = Root + "/Art/Tiles/Square_Ground.asset";
        AssetDatabase.DeleteAsset(tilePath);
        AssetDatabase.CreateAsset(tile, tilePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
        if (tile == null || tile.sprite == null)
        {
            Debug.LogError("Плитка или её спрайт не загрузились: " + tilePath);
            return;
        }

        // 4. Новая сцена
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Камера
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 7f;
        cam.backgroundColor = new Color(0.08f, 0.08f, 0.12f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(0, 3, -10);

        // Grid + Ground
        var gridGo = new GameObject("Grid");
        gridGo.AddComponent<Grid>();

        var groundGo = new GameObject("Ground");
        groundGo.transform.SetParent(gridGo.transform);
        var tilemap = groundGo.AddComponent<Tilemap>();
        groundGo.AddComponent<TilemapRenderer>();

        // CompositeCollider2D сам добавляет Rigidbody2D
        groundGo.AddComponent<CompositeCollider2D>();
        var groundRb = groundGo.GetComponent<Rigidbody2D>();
        groundRb.bodyType = RigidbodyType2D.Static;
        var tc = groundGo.AddComponent<TilemapCollider2D>();
        tc.compositeOperation = Collider2D.CompositeOperation.Merge;
        groundGo.layer = LayerMask.NameToLayer("Ground");

        // Рисуем пол и платформы
        for (int x = -15; x <= 14; x++) tilemap.SetTile(new Vector3Int(x, -1, 0), tile);
        for (int x = -6; x <= -3; x++) tilemap.SetTile(new Vector3Int(x, 2, 0), tile);
        for (int x = 2; x <= 5; x++) tilemap.SetTile(new Vector3Int(x, 4, 0), tile);
        for (int x = 8; x <= 11; x++) tilemap.SetTile(new Vector3Int(x, 6, 0), tile);
        tilemap.RefreshAllTiles();
        Debug.Log("Плиток на Ground: " + tilemap.GetUsedTilesCount());

        // Игрок
        var player = new GameObject("Player");
        player.transform.position = new Vector3(0, 2, 0);
        player.transform.localScale = new Vector3(0.8f, 1.6f, 1f);
        var sr = player.AddComponent<SpriteRenderer>();
        sr.sprite = square;
        sr.color = new Color(1f, 0.55f, 0.1f);
        sr.sortingOrder = 10;
        var rb = player.AddComponent<Rigidbody2D>();
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.freezeRotation = true;
        player.AddComponent<BoxCollider2D>();

        // 5. Сохраняем
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Test_Level готов: " + ScenePath + ". Нажми Play.");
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
        Debug.LogError("Нет свободных слоёв для " + layerName);
    }

    static Sprite CreateSquareSprite(string path)
    {
        if (!File.Exists(path))
        {
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            var px = new Color32[32 * 32];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
        }
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 32;
        imp.filterMode = FilterMode.Point;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
#endif
