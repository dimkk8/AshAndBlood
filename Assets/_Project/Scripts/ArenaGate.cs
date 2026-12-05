using System.Collections.Generic;
using UnityEngine;

public class ArenaGate : MonoBehaviour
{
    [Tooltip("Враги, которых нужно победить, чтобы открыть ворота")]
    public List<Health> enemies = new List<Health>();

    int alive;

    void Start()
    {
        alive = 0;
        foreach (var e in enemies)
        {
            if (e == null) continue;
            alive++;
            e.Died += OnEnemyDied;
        }
        if (alive == 0) Open();
    }

    void OnEnemyDied(Health h)
    {
        alive--;
        if (alive <= 0) Open();
    }

    void Open()
    {
        Destroy(gameObject);
    }
}
