using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Порядковый номер чекпоинта. Возрождение идёт только на чекпоинт с большим номером.")]
    public int order = 0;

    void OnTriggerEnter2D(Collider2D other)
    {
        Health touched = other.GetComponentInParent<Health>();
        if (touched == null || touched.team != Team.Player) return;

        // Чекпоинт общий для всех игроков
        foreach (var h in FindObjectsByType<Health>(FindObjectsSortMode.None))
        {
            if (h.team == Team.Player) h.SetRespawnPoint(transform.position, order);
        }
    }

    void OnDrawGizmos()
    {
        var c = GetComponent<BoxCollider2D>();
        if (c == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(c.bounds.center, c.bounds.size);
        Gizmos.DrawSphere(transform.position, 0.2f);
    }
}
