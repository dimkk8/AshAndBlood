using UnityEngine;

public enum Ability { Dash }

[RequireComponent(typeof(BoxCollider2D))]
public class AbilityPickup : MonoBehaviour
{
    public Ability ability = Ability.Dash;

    bool taken;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (taken) return;
        if (other.GetComponentInParent<PlayerController>() == null) return;
        taken = true;

        // Способности общие: получают оба игрока
        foreach (var p in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
        {
            if (ability == Ability.Dash) p.UnlockDash();
        }

        if (ability == Ability.Dash) ScreenMessage.Show("Получен рывок!", 3f);
        Destroy(gameObject);
    }

    void OnDrawGizmos()
    {
        var c = GetComponent<BoxCollider2D>();
        if (c == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(c.bounds.center, c.bounds.size);
    }
}
