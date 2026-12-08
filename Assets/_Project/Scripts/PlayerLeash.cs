using UnityEngine;

// Не даёт игрокам разойтись дальше, чем помещается в кадр камеры.
// Добавляется на камеру автоматически из CameraController.
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(CameraController))]
public class PlayerLeash : MonoBehaviour
{
    [Tooltip("Через сколько секунд игрок, оказавшийся слишком высоко над напарником, будет перенесён к нему")]
    [SerializeField] float rescueDelay = 1.5f;
    [Tooltip("Скачок позиции больше этого значения считается телепортом (возрождение) и не ограничивается")]
    [SerializeField] float teleportDistance = 2f;

    CameraController cam;
    Rigidbody2D prevA, prevB;
    Vector2 lastA, lastB;
    bool havePrev;
    float verticalExcessTime;

    void Awake()
    {
        cam = GetComponent<CameraController>();
    }

    static Vector2 Pos(Rigidbody2D rb)
    {
        return rb.simulated ? rb.position : (Vector2)rb.transform.position;
    }

    bool FindPair(out Rigidbody2D a, out Rigidbody2D b)
    {
        a = null;
        b = null;
        foreach (var t in cam.Targets)
        {
            if (t == null) continue;
            var rb = t.GetComponent<Rigidbody2D>();
            if (rb == null) continue;
            if (a == null) a = rb;
            else { b = rb; break; }
        }
        return a != null && b != null;
    }

    void Remember(Rigidbody2D a, Rigidbody2D b, Vector2 pa, Vector2 pb)
    {
        prevA = a;
        prevB = b;
        lastA = pa;
        lastB = pb;
        havePrev = true;
    }

    void FixedUpdate()
    {
        if (!FindPair(out Rigidbody2D a, out Rigidbody2D b))
        {
            havePrev = false;
            return;
        }

        Vector2 pa = Pos(a);
        Vector2 pb = Pos(b);

        if (!havePrev || a != prevA || b != prevB)
        {
            Remember(a, b, pa, pb);
            return;
        }

        float tp = teleportDistance * teleportDistance;
        if ((pa - lastA).sqrMagnitude > tp || (pb - lastB).sqrMagnitude > tp)
        {
            verticalExcessTime = 0f;
            Remember(a, b, pa, pb);
            return;
        }

        Vector2 max = cam.MaxSeparation;
        if (!(max.x > 0f) || !(max.y > 0f))
        {
            Remember(a, b, pa, pb);
            return;
        }
        LimitHorizontal(a, b, max.x);
        LimitVertical(a, b, max.y);

        Remember(a, b, Pos(a), Pos(b));
    }

    void LimitHorizontal(Rigidbody2D a, Rigidbody2D b, float maxX)
    {
        bool aAlive = a.simulated;
        bool bAlive = b.simulated;
        if (!aAlive && !bAlive) return;

        Vector2 pa = Pos(a);
        Vector2 pb = Pos(b);
        float dx = pa.x - pb.x;
        float sign = dx >= 0f ? 1f : -1f;
        float gap = Mathf.Abs(dx);
        float excess = gap - maxX;

        // Уже вышли за предел: возвращаем тех, кто удалялся
        if (excess > 0f)
        {
            bool aAway = aAlive && gap > Mathf.Abs(lastA.x - pb.x) + 0.0001f;
            bool bAway = bAlive && gap > Mathf.Abs(pa.x - lastB.x) + 0.0001f;
            if (!aAway && !bAway)
            {
                aAway = aAlive;
                bAway = bAlive;
            }
            int n = (aAway ? 1 : 0) + (bAway ? 1 : 0);
            float share = excess / n;
            if (aAway) a.position = new Vector2(pa.x - sign * share, pa.y);
            if (bAway) b.position = new Vector2(pb.x + sign * share, pb.y);
            pa = Pos(a);
            pb = Pos(b);
            gap = Mathf.Abs(pa.x - pb.x);
        }

        // Заранее ограничиваем скорость, чтобы не выйти за предел на следующем шаге физики
        float room = Mathf.Max(0f, maxX - gap);
        float allowed = room / Time.fixedDeltaTime;
        float outA = aAlive ? Mathf.Max(0f, a.linearVelocity.x * sign) : 0f;
        float outB = bAlive ? Mathf.Max(0f, -b.linearVelocity.x * sign) : 0f;
        float total = outA + outB;
        if (total > allowed && total > 0f)
        {
            float f = allowed / total;
            if (outA > 0f) a.linearVelocity = new Vector2(a.linearVelocity.x * f, a.linearVelocity.y);
            if (outB > 0f) b.linearVelocity = new Vector2(b.linearVelocity.x * f, b.linearVelocity.y);
        }
    }

    void LimitVertical(Rigidbody2D a, Rigidbody2D b, float maxY)
    {
        Vector2 pa = Pos(a);
        Vector2 pb = Pos(b);
        float dy = pa.y - pb.y;
        bool aUpper = dy >= 0f;

        Rigidbody2D upper = aUpper ? a : b;
        Rigidbody2D lower = aUpper ? b : a;
        Vector2 upperPos = aUpper ? pa : pb;
        Vector2 upperLast = aUpper ? lastA : lastB;
        Vector2 lowerPos = aUpper ? pb : pa;
        float gap = Mathf.Abs(dy);

        // Верхний игрок не может подниматься выше предела
        if (gap > maxY && upper.simulated && upperPos.y > upperLast.y + 0.0001f)
        {
            upper.position = new Vector2(upperPos.x, upperLast.y);
            if (upper.linearVelocity.y > 0f)
                upper.linearVelocity = new Vector2(upper.linearVelocity.x, 0f);
            upperPos = Pos(upper);
            gap = Mathf.Abs(upperPos.y - lowerPos.y);
        }

        // Напарник упал глубоко вниз: через паузу подтягиваем верхнего к нему
        if (gap > maxY)
        {
            verticalExcessTime += Time.fixedDeltaTime;
            if (verticalExcessTime >= rescueDelay && upper.simulated && lower.simulated)
            {
                upper.position = lowerPos;
                upper.linearVelocity = Vector2.zero;
                verticalExcessTime = 0f;
            }
        }
        else
        {
            verticalExcessTime = 0f;
        }

        // Заранее ограничиваем взлёт верхнего игрока
        if (upper.simulated)
        {
            float room = Mathf.Max(0f, maxY - gap);
            float fall = lower.simulated ? Mathf.Max(0f, -lower.linearVelocity.y) : 0f;
            float allowedUp = Mathf.Max(0f, room / Time.fixedDeltaTime - fall);
            if (upper.linearVelocity.y > allowedUp)
                upper.linearVelocity = new Vector2(upper.linearVelocity.x, allowedUp);
        }
    }
}
