using UnityEngine;

// Мерцание прозрачности спрайта (свечение фонарей)
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFlicker : MonoBehaviour
{
    public float baseAlpha = 0.55f;
    public float amplitude = 0.25f;
    public float speed = 2.2f;

    SpriteRenderer sr;
    float seed;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        seed = Random.value * 100f;
    }

    void Update()
    {
        if (sr == null) return;
        float n = Mathf.PerlinNoise(Time.time * speed, seed);
        Color c = sr.color;
        c.a = Mathf.Clamp01(baseAlpha + amplitude * (n - 0.5f) * 2f);
        sr.color = c;
    }
}
