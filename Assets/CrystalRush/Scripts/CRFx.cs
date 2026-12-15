using UnityEngine;

/// <summary>Cheap particle-like bursts made from small cubes (no particle materials needed).</summary>
public class CRFx : MonoBehaviour
{
    Vector3 vel;
    float life, maxLife;
    Vector3 startScale;
    Vector3 spin;

    public static void Burst(Vector3 pos, Color color, int count, float speed)
    {
        var mat = CRArt.Mat(color, 0.5f, color * 1.2f);
        for (int i = 0; i < count; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.name = "Shard";
            go.layer = 2;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.transform.position = pos;
            float s = Random.Range(0.12f, 0.28f);
            go.transform.localScale = Vector3.one * s;
            go.transform.rotation = Random.rotation;
            var fx = go.AddComponent<CRFx>();
            Vector3 dir = Random.onUnitSphere; dir.y = Mathf.Abs(dir.y) + 0.3f;
            fx.vel = dir.normalized * speed * Random.Range(0.6f, 1.2f);
            fx.maxLife = fx.life = Random.Range(0.45f, 0.8f);
            fx.startScale = go.transform.localScale;
            fx.spin = Random.insideUnitSphere * 720f;
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        vel += Vector3.up * -18f * dt;
        transform.position += vel * dt;
        transform.Rotate(spin * dt);
        life -= dt;
        transform.localScale = startScale * Mathf.Clamp01(life / maxLife);
        if (life <= 0f) Destroy(gameObject);
    }
}
