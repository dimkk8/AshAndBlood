using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(Health))]
public class EnemyWalker : MonoBehaviour
{
    [SerializeField] float speed = 2.5f;
    [Tooltip("Насколько далеко от стартовой точки враг уходит в каждую сторону")]
    [SerializeField] float patrolRange = 5f;
    [Tooltip("Сколько секунд враг стоит после получения удара")]
    [SerializeField] float hitPause = 0.4f;
    [SerializeField] LayerMask groundLayer;

    Rigidbody2D rb;
    BoxCollider2D col;
    Health health;
    float startX;
    int dir = 1;

    void Reset()
    {
        groundLayer = LayerMask.GetMask("Ground");
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<BoxCollider2D>();
        health = GetComponent<Health>();
        startX = transform.position.x;
        if (groundLayer.value == 0) groundLayer = LayerMask.GetMask("Ground");
    }

    void FixedUpdate()
    {
        if (Time.time - health.LastDamageTime < hitPause) return;

        Bounds b = col.bounds;

        // Стоит ли враг на земле
        bool onGround = Physics2D.Raycast(new Vector2(b.center.x, b.min.y + 0.05f), Vector2.down, 0.15f, groundLayer);
        if (!onGround) return;

        // Конец платформы впереди
        Vector2 footOrigin = new Vector2(b.center.x + dir * (b.extents.x + 0.05f), b.min.y + 0.1f);
        bool groundAhead = Physics2D.Raycast(footOrigin, Vector2.down, 0.4f, groundLayer);

        // Стена впереди
        bool wallAhead = Physics2D.Raycast(b.center, new Vector2(dir, 0f), b.extents.x + 0.1f, groundLayer);

        // Граница зоны патрулирования
        float offset = transform.position.x - startX;
        bool outOfRange = Mathf.Abs(offset) > patrolRange && Mathf.Sign(offset) == dir;

        if (!groundAhead || wallAhead || outOfRange) dir = -dir;

        rb.linearVelocity = new Vector2(dir * speed, rb.linearVelocity.y);
    }
}
