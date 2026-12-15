using UnityEngine;

/// <summary>Rotating hazard bar.</summary>
public class CRSpinner : MonoBehaviour
{
    public float speed = 70f, halfLength = 5f;
    Transform bar;

    public static CRSpinner Create(Transform parent, Vector3 pos, float halfLength, float speed)
    {
        var root = new GameObject("Spinner");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        var stone = CRArt.Mat(CRArt.StoneDark, 0.3f);
        CRArt.Shape(PrimitiveType.Cylinder, "Hub", root.transform, new Vector3(0, 0.5f, 0), new Vector3(1.2f, 0.5f, 1.2f), stone, true);
        var pivot = new GameObject("Bar").transform;
        pivot.SetParent(root.transform, false);
        pivot.localPosition = new Vector3(0, 0.75f, 0);
        var stripe = CRArt.Mat(CRArt.Enemy, 0.4f, CRArt.Enemy * 0.3f);
        CRArt.Shape(PrimitiveType.Cube, "Beam", pivot, Vector3.zero, new Vector3(halfLength * 2f, 0.45f, 0.45f), stripe, false);
        CRArt.Shape(PrimitiveType.Sphere, "TipA", pivot, new Vector3(halfLength, 0, 0), Vector3.one * 0.8f, stripe, false);
        CRArt.Shape(PrimitiveType.Sphere, "TipB", pivot, new Vector3(-halfLength, 0, 0), Vector3.one * 0.8f, stripe, false);
        var s = root.AddComponent<CRSpinner>();
        s.bar = pivot; s.halfLength = halfLength; s.speed = speed;
        return s;
    }

    void Update() { if (bar != null) bar.Rotate(0f, speed * Time.deltaTime, 0f); }

    public bool Touches(CRPlayer p)
    {
        if (p == null || bar == null) return false;
        Vector3 feet = p.transform.position;
        if (feet.y > bar.position.y + 0.5f || feet.y + 2f < bar.position.y - 0.3f) return false;
        Vector3 a = bar.position + bar.right * halfLength, b = bar.position - bar.right * halfLength;
        Vector2 P = new Vector2(feet.x, feet.z), A = new Vector2(a.x, a.z), B = new Vector2(b.x, b.z);
        Vector2 ab = B - A;
        float t = Mathf.Clamp01(Vector2.Dot(P - A, ab) / ab.sqrMagnitude);
        return Vector2.Distance(P, A + ab * t) < 0.75f;
    }
}
