using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider2D))]
public class LevelExit : MonoBehaviour
{
    [Tooltip("Имя сцены следующей локации (она должна быть в Build Settings). Пусто = локации ещё нет.")]
    [SerializeField] string nextScene = "";
    [SerializeField] float loadDelay = 1.5f;

    readonly HashSet<PlayerController> inside = new HashSet<PlayerController>();
    bool finished;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (finished) return;
        var p = other.GetComponentInParent<PlayerController>();
        if (p == null) return;
        inside.Add(p);
        CheckAllInside();
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (finished) return;
        var p = other.GetComponentInParent<PlayerController>();
        if (p == null) return;
        inside.Remove(p);
    }

    void CheckAllInside()
    {
        int required = FindObjectsByType<PlayerController>(FindObjectsSortMode.None).Length;
        if (inside.Count < required)
        {
            ScreenMessage.Show("Ждём напарника...", 2f);
            return;
        }

        finished = true;
        if (string.IsNullOrEmpty(nextScene) || nextScene == "Hub" || !Application.CanStreamedLevelBeLoaded(nextScene))
        {
            ScreenMessage.Show("Пролог пройден! Следующая локация ещё в разработке.", 10f);
            return;
        }

        ScreenMessage.Show("Пролог пройден!", loadDelay + 1f);
        Invoke(nameof(LoadNext), loadDelay);
    }

    void LoadNext()
    {
        SceneManager.LoadScene(nextScene);
    }

    void OnDrawGizmos()
    {
        var c = GetComponent<BoxCollider2D>();
        if (c == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(c.bounds.center, c.bounds.size);
    }
}
