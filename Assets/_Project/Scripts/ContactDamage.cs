using UnityEngine;

public class ContactDamage : MonoBehaviour
{
    [SerializeField] int damage = 1;
    [SerializeField] float knockbackX = 9f;
    [SerializeField] float knockbackY = 7f;

    void OnCollisionEnter2D(Collision2D c)
    {
        Hit(c.collider);
    }

    void OnCollisionStay2D(Collision2D c)
    {
        Hit(c.collider);
    }

    void Hit(Collider2D other)
    {
        Health h = other.GetComponentInParent<Health>();
        if (h == null || h.team != Team.Player) return;

        float dir = Mathf.Sign(other.transform.position.x - transform.position.x);
        if (dir == 0f) dir = 1f;
        h.TakeDamage(damage, new Vector2(dir * knockbackX, knockbackY));
    }
}
