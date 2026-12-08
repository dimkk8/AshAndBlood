using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    [Header("Цели (если пусто, найдёт игроков сам)")]
    [SerializeField] List<Transform> targets = new List<Transform>();

    [Header("Сглаживание")]
    [SerializeField] float positionSmoothTime = 0.2f;
    [SerializeField] float zoomSmoothTime = 0.3f;

    [Header("Кадр")]
    [SerializeField] Vector2 lookOffset = new Vector2(0f, 1.5f);
    [Tooltip("Минимальный масштаб (половина высоты кадра в клетках). Больше число = камера дальше.")]
    [SerializeField] float minZoom = 9f;
    [Tooltip("Максимальный масштаб. Игроки не смогут разойтись дальше, чем помещаются в этот кадр.")]
    [SerializeField] float maxZoom = 11f;
    [Tooltip("Запас от края кадра до игроков")]
    [SerializeField] float edgePadding = 3f;

    Camera cam;
    Vector3 posVelocity;
    float zoomVelocity;

    public IReadOnlyList<Transform> Targets => targets;

    // Максимальное расстояние между игроками по X и Y, при котором оба видны в кадре на максимальном зуме
    public Vector2 MaxSeparation
    {
        get
        {
            float sx = 2f * (maxZoom * cam.aspect - edgePadding - Mathf.Abs(lookOffset.x));
            float sy = 2f * (maxZoom - edgePadding - Mathf.Abs(lookOffset.y));
            return new Vector2(Mathf.Max(sx, 1f), Mathf.Max(sy, 1f));
        }
    }

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;
        if (GetComponent<PlayerLeash>() == null) gameObject.AddComponent<PlayerLeash>();
    }

    void Start()
    {
        FindPlayersIfEmpty();
        if (targets.Count == 0)
            Debug.LogWarning("[Camera] В сцене не найдено ни одного игрока (PlayerController), камере не за кем следить.");
        SnapToTargets();
    }

    public void Register(Transform t)
    {
        if (!targets.Contains(t)) targets.Add(t);
    }

    public void Unregister(Transform t)
    {
        targets.Remove(t);
    }

    // Мгновенно ставит камеру на игроков (после загрузки сохранения)
    public void SnapNow()
    {
        FindPlayersIfEmpty();
        SnapToTargets();
    }

    void FindPlayersIfEmpty()
    {
        targets.RemoveAll(t => t == null);
        if (targets.Count > 0) return;
        foreach (var p in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            targets.Add(p.transform);
    }

    void SnapToTargets()
    {
        if (targets.Count == 0) return;
        GetFrame(out Vector3 center, out float size);
        transform.position = center;
        cam.orthographicSize = size;
    }

    void GetFrame(out Vector3 center, out float size)
    {
        Bounds b = new Bounds(targets[0].position, Vector3.zero);
        for (int i = 1; i < targets.Count; i++) b.Encapsulate(targets[i].position);

        center = new Vector3(b.center.x + lookOffset.x, b.center.y + lookOffset.y, transform.position.z);

        float sizeForHeight = b.size.y * 0.5f + edgePadding + Mathf.Abs(lookOffset.y);
        float sizeForWidth = (b.size.x * 0.5f + edgePadding + Mathf.Abs(lookOffset.x)) / cam.aspect;
        size = Mathf.Clamp(Mathf.Max(minZoom, sizeForHeight, sizeForWidth), minZoom, maxZoom);
    }

    void LateUpdate()
    {
        FindPlayersIfEmpty();
        if (targets.Count == 0) return;

        GetFrame(out Vector3 center, out float size);
        if (float.IsNaN(center.x) || float.IsNaN(center.y) || float.IsInfinity(center.x) || float.IsInfinity(center.y) || float.IsNaN(size))
        {
            Debug.LogWarning("[Camera] Получена некорректная позиция цели, кадр пропущен.");
            return;
        }
        transform.position = Vector3.SmoothDamp(transform.position, center, ref posVelocity, positionSmoothTime);
        cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, size, ref zoomVelocity, zoomSmoothTime);
    }
}
