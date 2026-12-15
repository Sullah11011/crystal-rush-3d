using UnityEngine;

/// <summary>Red patrol drone: circles its post, chases the player when close.</summary>
public class CRDrone : MonoBehaviour
{
    public Vector3 post;
    public float patrolRadius = 6f, patrolSpeed = 3f, chaseSpeed = 5.6f, senseRange = 9f;
    float angle;
    Transform eye;
    bool chasing;

    public static CRDrone Create(Transform parent, Vector3 post, float radius, float startAngle)
    {
        var root = new GameObject("Drone");
        root.transform.SetParent(parent, false);
        root.layer = 2;
        var red = CRArt.Mat(CRArt.Enemy, 0.6f, CRArt.Enemy * 0.25f, 0.3f);
        var dark = CRArt.Mat(new Color(0.15f, 0.15f, 0.18f), 0.6f, null, 0.5f);
        CRArt.Shape(PrimitiveType.Sphere, "Core", root.transform, Vector3.zero, Vector3.one * 1.1f, red, false);
        for (int i = 0; i < 6; i++)
        {
            var spike = CRArt.Shape(PrimitiveType.Cube, "Spike", root.transform, Vector3.zero, new Vector3(0.18f, 0.18f, 1.7f), dark, false);
            spike.transform.localRotation = Quaternion.Euler(i < 2 ? 90f * i : 0f, i >= 2 ? 45f + 90f * (i - 2) : 0f, 0f);
        }
        var eye = CRArt.Shape(PrimitiveType.Sphere, "Eye", root.transform, new Vector3(0, 0.1f, 0.48f), new Vector3(0.45f, 0.45f, 0.2f), CRArt.Mat(Color.white, 0.9f, new Color(1f, 0.9f, 0.6f) * 1.5f), false);
        foreach (Transform t in root.transform) t.gameObject.layer = 2;
        var d = root.AddComponent<CRDrone>();
        d.post = post; d.patrolRadius = radius; d.angle = startAngle;
        d.eye = eye.transform;
        root.transform.position = post + new Vector3(Mathf.Cos(startAngle), 0, Mathf.Sin(startAngle)) * radius;
        return d;
    }

    public void Tick(CRPlayer player, bool active)
    {
        float dt = Time.deltaTime;
        Vector3 pos = transform.position;
        Vector3 toPlayer = player != null ? player.Center - pos : Vector3.zero;
        float flatDist = new Vector2(toPlayer.x, toPlayer.z).magnitude;
        chasing = active && player != null && flatDist < senseRange && Mathf.Abs(toPlayer.y) < 3.5f
                  && Vector3.Distance(player.transform.position, post) < patrolRadius + senseRange + 4f;

        Vector3 goal;
        float speed;
        if (chasing) { goal = player.Center; speed = chaseSpeed; }
        else
        {
            angle += patrolSpeed / Mathf.Max(patrolRadius, 1f) * dt;
            goal = post + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * patrolRadius;
            speed = patrolSpeed * 1.5f;
        }
        goal.y = Mathf.Max(goal.y, post.y);
        goal.y += Mathf.Sin(Time.time * 3f + angle) * 0.25f;
        Vector3 next = Vector3.MoveTowards(pos, goal, speed * dt);
        Vector3 look = next - pos; look.y = 0;
        if (look.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 8f * dt);
        transform.position = next;
        if (eye != null) eye.localScale = chasing ? new Vector3(0.5f, 0.5f, 0.2f) : new Vector3(0.45f, 0.3f + Mathf.Abs(Mathf.Sin(Time.time * 2f)) * 0.15f, 0.2f);
    }

    public bool Touches(CRPlayer p) => p != null && Vector3.Distance(p.Center, transform.position) < 1.45f;
}
