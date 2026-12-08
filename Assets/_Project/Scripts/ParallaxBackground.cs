using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Фон игровой сцены в стиле главного меню: небо, дальний лес с замком, туман, снег, виньетка.
// Слои смещаются при движении камеры (параллакс). Использует картинки из Resources/Menu.
public class ParallaxBackground : MonoBehaviour
{
    [Tooltip("Левая граница уровня по X (для расчёта параллакса)")]
    public float levelMinX = -4f;
    [Tooltip("Правая граница уровня по X")]
    public float levelMaxX = 132f;

    class Layer
    {
        public RectTransform rt;
        public float margin;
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
    Camera cam;
    Canvas bgCanvas;
    Canvas fxCanvas;
    RectTransform bgRect;

    static Texture2D Load(string name)
    {
        return Resources.Load<Texture2D>("Menu/" + name);
    }

    void Awake()
    {
        cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("[Background] Нет камеры с тегом MainCamera, фон отключён.");
            enabled = false;
            return;
        }

        // Картинок фона пока нет: ничего не создаём, виден цвет камеры
        if (Load("sky") == null)
        {
            enabled = false;
            return;
        }

        bgCanvas = MakeCanvas("BackgroundCanvas", -50, 60f);
        fxCanvas = MakeCanvas("FxCanvas", 50, 5f);
        bgRect = (RectTransform)bgCanvas.transform;
        Build();
    }

    Canvas MakeCanvas(string canvasName, int order, float distance)
    {
        var c = UIFactory.CreateCanvas(canvasName, order);
        c.transform.SetParent(transform, false);
        c.renderMode = RenderMode.ScreenSpaceCamera;
        c.worldCamera = cam;
        c.planeDistance = distance;
        var raycaster = c.GetComponent<GraphicRaycaster>();
        if (raycaster != null) raycaster.enabled = false;
        return c;
    }

    void Build()
    {
        var sky = Load("sky");
        if (sky == null)
        {
            var solid = UIFactory.CreateImage(bgCanvas.transform, "Fallback", new Color(0.04f, 0.07f, 0.10f, 1f));
            UIFactory.Stretch(solid.rectTransform);
            Debug.LogWarning("[Background] Не найдены картинки Resources/Menu. Запусти Tools → Setup → Build Main Menu.");
            return;
        }

        AddLayer(bgCanvas, "Sky", sky, 1.04f, true);
        AddLayer(bgCanvas, "Far", Load("far"), 1.10f, true);
        AddFog(bgCanvas, Load("fog"), 0.004f, 0.45f);
        AddLayer(bgCanvas, "Mid", Load("mid"), 1.18f, true);
        AddFog(bgCanvas, Load("fog"), -0.006f, 0.35f);

        AddSnow(fxCanvas, Load("snow"), 1.8f, 0.35f, 0.030f, 0.010f, 0.0f);
        AddSnow(fxCanvas, Load("snow"), 1.1f, 0.50f, 0.055f, 0.016f, 2.1f);
        AddLayer(fxCanvas, "Vignette", Load("vignette"), 1.0f, false);
    }

    RawImage AddLayer(Canvas canvas, string layerName, Texture2D tex, float scale, bool parallax)
    {
        if (tex == null) return null;

        var wrapper = UIFactory.CreateRect(layerName + "_Root", canvas.transform);
        UIFactory.Stretch(wrapper);
        wrapper.localScale = Vector3.one * scale;

        var imgRt = UIFactory.CreateRect("Image", wrapper);
        var raw = imgRt.gameObject.AddComponent<RawImage>();
        raw.texture = tex;
        raw.raycastTarget = false;

        var fitter = imgRt.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = (float)tex.width / tex.height;

        if (parallax) layers.Add(new Layer { rt = wrapper, margin = (scale - 1f) * 0.5f * 0.9f });
        return raw;
    }

    void AddFog(Canvas canvas, Texture2D tex, float speedX, float alpha)
    {
        var raw = AddLayer(canvas, "Fog", tex, 1.0f, false);
        if (raw == null) return;
        raw.color = new Color(1f, 1f, 1f, alpha);
        scrollers.Add(new Scroller { img = raw, tiles = 1f, speed = new Vector2(speedX, 0f) });
    }

    void AddSnow(Canvas canvas, Texture2D tex, float tiles, float alpha, float fallSpeed, float sway, float phase)
    {
        var raw = AddLayer(canvas, "Snow", tex, 1.0f, false);
        if (raw == null) return;
        raw.color = new Color(1f, 1f, 1f, alpha);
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

    void LateUpdate()
    {
        if (cam == null) return;

        // Параллакс: положение камеры внутри уровня сдвигает слои, дальние слои двигаются меньше
        float w = bgRect.rect.width;
        float h = bgRect.rect.height;
        Vector3 cp = cam.transform.position;
        float tx = Mathf.Clamp(Mathf.InverseLerp(levelMinX, levelMaxX, cp.x) * 2f - 1f, -1f, 1f);
        float ty = Mathf.Clamp((cp.y - 3f) / 12f, -1f, 1f);
        foreach (var l in layers)
            l.rt.anchoredPosition = new Vector2(-tx * l.margin * w, -ty * l.margin * h);

        // Туман и снег
        float dt = Time.deltaTime;
        float t = Time.time;
        foreach (var s in scrollers)
        {
            s.offset += s.speed * dt;
            s.offset.x = Mathf.Repeat(s.offset.x, 1f);
            s.offset.y = Mathf.Repeat(s.offset.y, 1f);
            float sway = s.swayAmp * Mathf.Sin(t * s.swayFreq + s.phase);
            s.img.uvRect = new Rect(s.offset.x + sway, s.offset.y, s.tiles, s.tiles);
        }
    }
}
