using UnityEngine;

/// <summary>A collectible crystal that spins and bobs.</summary>
public class CRCrystal : MonoBehaviour
{
    public bool gold;
    Vector3 basePos;
    float phase;

    void Start() { basePos = transform.position; phase = Random.value * 10f; }

    void Update()
    {
        transform.Rotate(0f, (gold ? 140f : 90f) * Time.deltaTime, 0f, Space.World);
        transform.position = basePos + Vector3.up * Mathf.Sin(Time.time * 2.2f + phase) * 0.22f;
    }

    public static CRCrystal Create(Transform parent, Vector3 pos, bool gold)
    {
        var root = new GameObject(gold ? "GoldCrystal" : "Crystal");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        Color c = gold ? CRArt.CrystalGold : CRArt.Crystal;
        var mat = CRArt.Mat(c, 0.9f, c * (gold ? 1.6f : 1.3f), 0.2f);
        float s = gold ? 1.25f : 0.85f;
        // Octahedron look: a cube rotated 45 degrees, stretched upward
        var a = CRArt.Shape(PrimitiveType.Cube, "Gem", root.transform, Vector3.zero, new Vector3(0.55f, 0.55f, 0.55f) * s, mat, false);
        a.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
        a.transform.localScale = new Vector3(0.5f, 0.8f, 0.5f) * s;
        root.layer = 2; a.layer = 2;
        var cr = root.AddComponent<CRCrystal>();
        cr.gold = gold;
        return cr;
    }
}
