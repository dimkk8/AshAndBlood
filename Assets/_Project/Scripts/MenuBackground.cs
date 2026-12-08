using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Общая разметка фона: сюда ссылаются и генератор текстур (Editor), и само меню
public static class MenuArtLayout
{
    // Положение ламп на слое "near" (доли ширины и высоты картинки, v считается снизу)
    public static readonly Vector2[] LanternPositions =
    {
        new Vector2(0.205f, 0.455f),
        new Vector2(0.715f, 0.430f)
    };

    // Половина ширины мерцающего свечения (в долях ширины картинки)
    public const float LanternGlowHalfWidth = 0.085f;
}

// Фон главного меню. Текстуры берутся из Resources/Menu (sky, far, mid, near, fog, snow, vignette, glow).
// Если положить туда background_custom.png, будет показана эта картинка вместо слоёв.
public class MenuBackground : MonoBehaviour
{
    class Layer
    {
        public RectTransform rt;
        public float parallax;
    }

    class Scroller
    {
        public RawImage img;
        public float tiles = 1f;
        public Vector2 offset;
        public Vector2 speed;
        public float swayAmp;
        public float swayFreq;
        public float phase;
    }

    readonly List<Layer> layers = new List<Layer>();
    readonly List<Scroller> scrollers = new List<Scroller>();
    readonly List<RawImage> glows = new List<RawImage>();
    Vector2 mouse;
    RectTransform root;

    static Texture2D Load(string name)
    {
        return Resources.Load<Texture2D>("Menu/" + name);
    }

    public void Build(RectTransform parent)
    {
        root = parent;

        var custom = Load("background_custom");
        var sky = Load("sky");

        if (custom == null && sky == null)
        {
            var fallback = UIFactory.CreateImage(parent, "Fallback", new Color(0.04f, 0.07f, 0.10f, 1f));
            UIFactory.Stretch(fallback.rectTransform);
            Debug.Log("[Menu] Картинок фона нет (Assets/_Project/Resources/Menu), показан простой тёмный фон.");
            return;
        }

        if (custom != null)
        {
            AddLayer("Custom", custom, 14f, Color.white);
            AddFog(Load("fog"), 0.006f, 0.35f, 18f);
            AddSnow(Load("snow"), 2.0f, 0.55f, 0.025f, 20f, 0.010f, 0.0f);
            AddSnow(Load("snow"), 1.2f, 0.80f, 0.050f, 36f, 0.015f, 1.7f);
            AddLayer("Vignette", Load("vignette"), 0f, Color.white);
            return;
        }

        AddLayer("Sky", sky, 4f, Color.white);
        AddLayer("Far", Load("far"), 8f, Color.white);
        AddFog(Load("fog"), 0.004f, 0.55f, 10f);
        AddSnow(Load("snow"), 2.6f, 0.40f, 0.018f, 12f, 0.008f, 0.0f);
        AddLayer("Mid", Load("mid"), 18f, Color.white);
        AddFog(Load("fog"), -0.007f, 0.45f, 22f);
        AddSnow(Load("snow"), 1.8f, 0.60f, 0.032f, 26f, 0.012f, 1.3f);

        var near = AddLayer("Near", Load("near"), 36f, Color.white);
        AddLanternGlows(near);

        AddSnow(Load("snow"), 1.0f, 0.85f, 0.060f, 48f, 0.018f, 2.6f);
        AddLayer("Vignette", Load("vignette"), 0f, Color.white);
    }

    // Слой картинки на весь экран с сохранением пропорций (картинка перекрывает экран целиком)
    RawImage AddLayer(string name, Texture2D tex, float parallax, Color tint)
    {
        if (tex == null) return null;

        var wrapper = UIFactory.CreateRect(name + "_Root", root);
        UIFactory.Stretch(wrapper);
        wrapper.localScale = Vector3.one * 1.035f;

        var imgRt = UIFactory.CreateRect("Image", wrapper);
        var raw = imgRt.gameObject.AddComponent<RawImage>();
        raw.texture = tex;
        raw.color = tint;
        raw.raycastTarget = false;

        var fitter = imgRt.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = (float)tex.width / tex.height;

        if (parallax > 0f) layers.Add(new Layer { rt = wrapper, parallax = parallax });
        return raw;
    }

    void AddFog(Texture2D tex, float speedX, float alpha, float parallax)
    {
        var raw = AddLayer("Fog", tex, parallax, new Color(1f, 1f, 1f, alpha));
        if (raw == null) return;
        scrollers.Add(new Scroller { img = raw, tiles = 1f, speed = new Vector2(speedX, 0f) });
    }

    void AddSnow(Texture2D tex, float tiles, float alpha, float fallSpeed, float parallax, float sway, float phase)
    {
        var raw = AddLayer("Snow", tex, parallax, new Color(1f, 1f, 1f, alpha));
        if (raw == null) return;
        scrollers.Add(new Scroller
        {
            img = raw,
            tiles = tiles,
            speed = new Vector2(0.004f, fallSpeed),
            swayAmp = sway,
            swayFreq = 0.45f,
            phase = phase
        });
    }

    void AddLanternGlows(RawImage near)
    {
        var glowTex = Load("glow");
        if (near == null || glowTex == null) return;

        float hw = MenuArtLayout.LanternGlowHalfWidth;
        float hh = hw * (16f / 9f); // чтобы свечение было круглым на картинке 16:9

        foreach (var pos in MenuArtLayout.LanternPositions)
        {
            var rt = UIFactory.CreateRect("LanternGlow", near.transform);
            rt.anchorMin = new Vector2(pos.x - hw, pos.y - hh);
            rt.anchorMax = new Vector2(pos.x + hw, pos.y + hh);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.texture = glowTex;
            raw.color = new Color(1f, 1f, 1f, 0.6f);
            raw.raycastTarget = false;
            glows.Add(raw);
        }
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;

        // Лёгкий параллакс от положения мыши
        Vector2 target = Vector2.zero;
        if (Mouse.current != null && Screen.width > 0 && Screen.height > 0)
        {
            Vector2 p = Mouse.current.position.ReadValue();
            target = new Vector2(
                Mathf.Clamp(p.x / Screen.width - 0.5f, -0.5f, 0.5f),
                Mathf.Clamp(p.y / Screen.height - 0.5f, -0.5f, 0.5f));
        }
        mouse = Vector2.Lerp(mouse, target, 1f - Mathf.Exp(-3f * dt));

        foreach (var l in layers)
            l.rt.anchoredPosition = new Vector2(-mouse.x, -mouse.y) * l.parallax;

        // Туман и снег: прокрутка текстуры
        foreach (var s in scrollers)
        {
            s.offset += s.speed * dt;
            s.offset.x = Mathf.Repeat(s.offset.x, 1f);
            s.offset.y = Mathf.Repeat(s.offset.y, 1f);
            float sway = s.swayAmp * Mathf.Sin(t * s.swayFreq + s.phase);
            s.img.uvRect = new Rect(s.offset.x + sway, s.offset.y, s.tiles, s.tiles);
        }

        // Мерцание ламп
        for (int i = 0; i < glows.Count; i++)
        {
            float n = Mathf.PerlinNoise(t * 2.2f, i * 7.3f);
            Color c = glows[i].color;
            c.a = 0.45f + 0.35f * n;
            glows[i].color = c;
        }
    }
}
