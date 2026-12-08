using System;
using System.Collections;
using UnityEngine;

public enum Team { Player, Enemy }

public class Health : MonoBehaviour
{
    public Team team = Team.Enemy;
    public int maxHealth = 5;
    [Tooltip("Секунды неуязвимости после получения удара")]
    public float invulnerabilityTime = 0.1f;
    [Tooltip("Секунды, на которые игрок теряет управление после удара")]
    public float stunTime = 0.25f;
    [Tooltip("Через сколько секунд игрок возродится")]
    public float respawnDelay = 1.5f;
    [Tooltip("Если упасть ниже этой высоты, персонаж погибает")]
    public float fallKillY = -30f;
    [Tooltip("Временная надпись с HP над персонажем")]
    public bool showDebugHp = true;

    [Header("Автоматическая точка возрождения (только игроки)")]
    public bool autoRespawnPoint = true;
    [Tooltip("Как часто запоминается безопасная точка, сек")]
    public float safePointInterval = 0.25f;
    [Tooltip("Рядом с врагами в этом радиусе точка не запоминается")]
    public float safePointEnemyRadius = 3f;

    public int Current { get; private set; }
    public bool IsDead { get; private set; }
    public float LastDamageTime { get; private set; } = -999f;
    public event Action<Health> Died;

    Rigidbody2D rb;
    SpriteRenderer sr;
    PlayerController pc;
    Color baseColor = Color.white;
    Vector3 spawnPosition;
    float invulnerableUntil;
    int checkpointOrder = -1;
    float nextSafeCheck;
    static GUIStyle labelStyle;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        pc = GetComponent<PlayerController>();
        if (sr != null) baseColor = sr.color;
        spawnPosition = transform.position;
        Current = maxHealth;
    }

    void Update()
    {
        if (!IsDead && transform.position.y < fallKillY)
        {
            Current = 0;
            Die();
            return;
        }
        TrackSafePoint();
    }

    // Постоянно запоминаем последнее безопасное место: новое заменяет старое.
    // Возрождение и возврат после падения в яму идут именно туда.
    void TrackSafePoint()
    {
        if (!autoRespawnPoint || team != Team.Player || IsDead || pc == null) return;
        if (Time.time < nextSafeCheck) return;
        nextSafeCheck = Time.time + safePointInterval;

        if (pc.IsDashing || pc.IsStunned || !pc.IsStandingSecurely()) return;

        // Не запоминаем места рядом с живыми врагами
        Collider2D[] near = Physics2D.OverlapCircleAll(transform.position, safePointEnemyRadius);
        foreach (var c in near)
        {
            Health other = c.GetComponentInParent<Health>();
            if (other != null && other.team == Team.Enemy && !other.IsDead) return;
        }

        spawnPosition = transform.position;
    }

    // Возвращает true, если урон прошёл
    public bool TakeDamage(int amount, Vector2 knockback)
    {
        if (IsDead) return false;
        if (Time.time < invulnerableUntil) return false;
        if (pc != null && pc.IsDashing) return false; // во время рывка игрок неуязвим

        Current -= amount;
        invulnerableUntil = Time.time + invulnerabilityTime;
        LastDamageTime = Time.time;

        if (pc != null) pc.ApplyKnockback(knockback, stunTime);
        else if (rb != null) rb.linearVelocity = knockback;

        if (sr != null) StartCoroutine(Flash());
        if (Current <= 0) Die();
        return true;
    }

    // Чекпоинт: запоминаем точку возрождения (только вперёд по порядку)
    public void SetRespawnPoint(Vector3 pos, int order)
    {
        if (order <= checkpointOrder) return;
        checkpointOrder = order;
        spawnPosition = pos;
    }

    // Падение в пропасть: возврат на последний чекпоинт и потеря HP
    public void FallReset(int damage = 1)
    {
        if (IsDead) return;
        transform.position = spawnPosition;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (pc != null) pc.ResetState();
        invulnerableUntil = Time.time + 1f;
        Current -= damage;
        if (Current <= 0) Die();
    }

    // Мгновенная смерть (например, враг упал в пропасть)
    public void Kill()
    {
        if (IsDead) return;
        Current = 0;
        Die();
    }

    // Текущая точка возрождения (её же сохраняем на диск)
    public Vector3 RespawnPosition { get { return spawnPosition; } }

    // Перенос персонажа в точку (при загрузке сохранения): точка возрождения тоже обновляется
    public void TeleportTo(Vector3 pos)
    {
        transform.position = pos;
        spawnPosition = pos;
        if (rb != null)
        {
            rb.position = pos;
            rb.linearVelocity = Vector2.zero;
        }
    }

    IEnumerator Flash()
    {
        sr.color = Color.white;
        yield return new WaitForSeconds(0.08f);
        if (!IsDead && sr != null) sr.color = baseColor;
    }

    void Die()
    {
        IsDead = true;
        Died?.Invoke(this);

        if (team == Team.Enemy)
        {
            Destroy(gameObject);
            return;
        }

        if (sr != null) sr.enabled = false;
        if (pc != null) pc.enabled = false;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }
        Invoke(nameof(Respawn), respawnDelay);
    }

    void Respawn()
    {
        transform.position = spawnPosition;
        if (rb != null)
        {
            rb.simulated = true;
            rb.linearVelocity = Vector2.zero;
        }
        if (sr != null)
        {
            sr.enabled = true;
            sr.color = baseColor;
        }
        if (pc != null)
        {
            pc.ResetState();
            pc.enabled = true;
        }
        Current = maxHealth;
        IsDead = false;
        invulnerableUntil = Time.time + 1.5f;
    }

    void OnGUI()
    {
        if (!showDebugHp || IsDead || Camera.main == null) return;
        Vector3 p = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 1.4f);
        if (p.z < 0f) return;
        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.alignment = TextAnchor.MiddleCenter;
            labelStyle.fontStyle = FontStyle.Bold;
        }
        GUI.Label(new Rect(p.x - 40f, Screen.height - p.y - 10f, 80f, 20f), Current + " / " + maxHealth, labelStyle);
    }
}
