using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class LevelExit : MonoBehaviour
{
    [SerializeField] string message = "Пролог пройден!";

    bool done;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (done) return;
        if (other.GetComponentInParent<PlayerController>() == null) return;
        done = true;
        ScreenMessage.Show(message, 10f);
    }

    void OnDrawGizmos()
    {
        var c = GetComponent<BoxCollider2D>();
        if (c == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(c.bounds.center, c.bounds.size);
    }
}
