using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class KillZone : MonoBehaviour
{
    [SerializeField] int playerDamage = 1;

    void OnTriggerEnter2D(Collider2D other)
    {
        Health h = other.GetComponentInParent<Health>();
        if (h == null) return;

        if (h.team == Team.Player) h.FallReset(playerDamage);
        else h.Kill();
    }

    void OnDrawGizmos()
    {
        var c = GetComponent<BoxCollider2D>();
        if (c == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(c.bounds.center, c.bounds.size);
    }
}
