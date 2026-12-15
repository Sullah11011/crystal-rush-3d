using UnityEngine;

/// <summary>Bounce pad that launches the player upward.</summary>
public class CRPad : MonoBehaviour
{
    public float launch = 22f;
    Transform top;
    float pulse;

    public static CRPad Create(Transform parent, Vector3 pos)
    {
        var root = new GameObject("BouncePad");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        CRArt.Shape(PrimitiveType.Cylinder, "Base", root.transform, new Vector3(0, 0.15f, 0), new Vector3(2.6f, 0.15f, 2.6f), CRArt.Mat(CRArt.StoneDark, 0.3f), true);
        var t = CRArt.Shape(PrimitiveType.Cylinder, "Top", root.transform, new Vector3(0, 0.36f, 0), new Vector3(2.0f, 0.06f, 2.0f), CRArt.Mat(CRArt.Pad, 0.5f, CRArt.Pad * 0.8f), false);
        var arrow = CRArt.Shape(PrimitiveType.Cube, "Arrow", root.transform, new Vector3(0, 0.45f, 0), new Vector3(0.3f, 0.05f, 1.2f), CRArt.Mat(Color.white, 0.5f, Color.white * 0.6f), false);
        arrow.transform.localRotation = Quaternion.Euler(0, 45f, 0);
        var p = root.AddComponent<CRPad>();
        p.top = t.transform;
        return p;
    }

    void Update()
    {
        pulse = Mathf.MoveTowards(pulse, 0f, 3f * Time.deltaTime);
        if (top != null) top.localScale = new Vector3(2.0f + pulse * 0.6f, 0.06f, 2.0f + pulse * 0.6f);
    }

    public bool TryBounce(CRPlayer p)
    {
        if (p == null) return false;
        Vector3 d = p.transform.position - transform.position;
        if (new Vector2(d.x, d.z).magnitude < 1.3f && d.y > -0.2f && d.y < 0.9f && p.VerticalVelocity <= 0.5f)
        {
            p.Launch(launch);
            pulse = 1f;
            return true;
        }
        return false;
    }
}
