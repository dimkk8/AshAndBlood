using UnityEngine;

// Блок земли: картинка и коллизия в одном объекте, поэтому они не могут разойтись.
// Размер меняется инструментом Rect Tool (клавиша T) прямо в Scene view.
// При старте блок сам проверяет себя и чинит типичные поломки, сообщая об этом в Console.
[ExecuteAlways]
[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class LevelBlock : MonoBehaviour
{
    [Tooltip("Снежная шапка сверху блока")]
    public bool snowCap = true;

    const string CapName = "SnowCap";
    const float CapHeight = 0.25f;
    static Sprite fallbackSprite;

    SpriteRenderer sr;
    BoxCollider2D col;

    void OnEnable()
    {
        Repair();
    }

#if UNITY_EDITOR
    // В редакторе шапка следует за размером блока при изменении Rect Tool
    void Update()
    {
        if (!Application.isPlaying) SyncCap();
    }
#endif

    void Repair()
    {
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<BoxCollider2D>();
        if (sr == null || col == null) return;

        if (sr.sprite == null)
        {
            Vector2 size = sr.size;
            sr.sprite = LoadSprite("Game/ground", true);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            if (size.x > 0.01f && size.y > 0.01f) sr.size = size;
            Warn("не было картинки, подставлена запасная");
        }

        if (!col.enabled)
        {
            col.enabled = true;
            Warn("коллайдер был выключен, включён");
        }
        if (col.isTrigger)
        {
            col.isTrigger = false;
            Warn("коллайдер был триггером, исправлено");
        }

        Vector2 want = sr.size;
        if (want.x > 0.01f && want.y > 0.01f && (col.size - want).sqrMagnitude > 0.0001f)
        {
            col.size = want;
            Warn("размер коллайдера не совпадал с картинкой, исправлено");
        }

        int ground = LayerMask.NameToLayer("Ground");
        if (ground >= 0 && gameObject.layer != ground)
        {
            gameObject.layer = ground;
            Warn("слой исправлен на Ground");
        }

        if (snowCap) EnsureCap();
    }

    void EnsureCap()
    {
        Transform cap = transform.Find(CapName);
        if (cap == null)
        {
            Sprite capSprite = LoadSprite("Game/snowcap", false);
            if (capSprite == null) return;

            var go = new GameObject(CapName);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = capSprite;
            r.drawMode = SpriteDrawMode.Tiled;
            r.tileMode = SpriteTileMode.Continuous;
            r.sortingOrder = 1;
        }
        SyncCap();
    }

    void SyncCap()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (sr == null) return;

        Transform cap = transform.Find(CapName);
        if (cap == null) return;
        var r = cap.GetComponent<SpriteRenderer>();
        if (r == null) return;

        Vector2 size = sr.size;
        Vector2 capSize = new Vector2(size.x, CapHeight);
        if ((r.size - capSize).sqrMagnitude > 0.0001f) r.size = capSize;

        Vector3 pos = new Vector3(0f, size.y * 0.5f - CapHeight * 0.5f + 0.06f, 0f);
        if ((cap.localPosition - pos).sqrMagnitude > 0.0001f) cap.localPosition = pos;
    }

    void Warn(string message)
    {
        if (Application.isPlaying) Debug.LogWarning("[Terrain] " + name + ": " + message);
    }

    static Sprite LoadSprite(string path, bool allowFallback)
    {
        var s = Resources.Load<Sprite>(path);
        if (s != null) return s;
        return allowFallback ? GetFallback() : null;
    }

    // Запасная картинка, которая создаётся кодом и не зависит ни от каких файлов
    static Sprite GetFallback()
    {
        if (fallbackSprite == null)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(70, 85, 105, 255);
            tex.SetPixels32(px);
            tex.Apply();
            tex.filterMode = FilterMode.Point;
            tex.hideFlags = HideFlags.HideAndDontSave;

            fallbackSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            fallbackSprite.hideFlags = HideFlags.HideAndDontSave;
        }
        return fallbackSprite;
    }
}
