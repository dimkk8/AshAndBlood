using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerController), typeof(Health))]
public class PlayerCombat : MonoBehaviour
{
    [Header("Удар")]
    [SerializeField] int damage = 1;
    [SerializeField] Vector2 hitboxSize = new Vector2(1.6f, 1.4f);
    [SerializeField] float cooldown = 0.35f;

    [Header("Отбрасывание цели")]
    [SerializeField] float knockbackX = 10f;
    [SerializeField] float knockbackY = 5f;

    PlayerController pc;
    Health myHealth;
    BoxCollider2D col;
    SpriteRenderer sr;
    float nextAttackTime;
    readonly HashSet<Health> hitBuffer = new HashSet<Health>();

    void Awake()
    {
        pc = GetComponent<PlayerController>();
        myHealth = GetComponent<Health>();
        col = GetComponent<BoxCollider2D>();
        sr = GetComponent<SpriteRenderer>();
    }

    void OnEnable()
    {
        pc.AttackPressed += TryAttack;
    }

    void OnDisable()
    {
        pc.AttackPressed -= TryAttack;
    }

    void TryAttack()
    {
        if (Time.time < nextAttackTime) return;
        if (pc.IsStunned || pc.IsDashing) return;
        nextAttackTime = Time.time + cooldown;

        Bounds b = col.bounds;
        float offsetX = pc.Facing * (b.extents.x + hitboxSize.x * 0.5f);
        Vector2 center = new Vector2(b.center.x + offsetX, b.center.y);

        ShowSlash(center);

        hitBuffer.Clear();
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, hitboxSize, 0f);
        foreach (var c in hits)
        {
            Health h = c.GetComponentInParent<Health>();
            if (h == null || h == myHealth || h.team == myHealth.team) continue;
            if (!hitBuffer.Add(h)) continue;

            float dir = Mathf.Sign(h.transform.position.x - transform.position.x);
            if (dir == 0f) dir = pc.Facing;
            h.TakeDamage(damage, new Vector2(dir * knockbackX, knockbackY));
        }
    }

    // Временная визуализация удара: полупрозрачный прямоугольник на 0.1 сек
    void ShowSlash(Vector2 center)
    {
        if (sr == null || sr.sprite == null) return;
        var go = new GameObject("Slash");
        go.transform.position = center;
        go.transform.localScale = new Vector3(hitboxSize.x, hitboxSize.y, 1f);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = sr.sprite;
        r.color = new Color(1f, 1f, 1f, 0.45f);
        r.sortingOrder = 11;
        Destroy(go, 0.1f);
    }
}
