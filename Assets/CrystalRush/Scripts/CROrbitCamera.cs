using UnityEngine;

/// <summary>
/// Mouse-orbit follow camera with smoothing, scroll zoom and wall collision.
/// When no player control is active it slowly circles the island (title screen).
/// </summary>
public class CROrbitCamera : MonoBehaviour
{
    public Transform target;
    public float distance = 9f, minDistance = 4f, maxDistance = 15f;
    public float height = 1.6f;
    public float sensitivity = 0.12f;
    public float minPitch = -15f, maxPitch = 65f;
    public bool userControl;
    public bool attract = true; // title-screen fly-around

    float yaw, pitch = 18f;
    Vector3 focus;
    float shake;

    public void SnapBehind(float heading)
    {
        yaw = heading; pitch = 18f;
        if (target != null) focus = target.position + Vector3.up * height;
    }

    public void Shake(float amount) => shake = Mathf.Max(shake, amount);

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        if (attract || target == null)
        {
            yaw += 8f * dt;
            var rot = Quaternion.Euler(28f, yaw, 0f);
            Vector3 c = new Vector3(0, 6f, 0);
            transform.position = c - rot * Vector3.forward * 55f;
            transform.rotation = Quaternion.LookRotation(c - transform.position);
            return;
        }

        if (userControl && Time.timeScale > 0f)
        {
            Vector2 d = CRInput.MouseDelta * sensitivity;
            yaw += d.x;
            pitch = Mathf.Clamp(pitch - d.y, minPitch, maxPitch);
            if (CRInput.Held(KeyCode.Q)) yaw -= 120f * dt;
            if (CRInput.Held(KeyCode.E)) yaw += 120f * dt;
            distance = Mathf.Clamp(distance - CRInput.Scroll * 1.2f, minDistance, maxDistance);
        }

        Vector3 want = target.position + Vector3.up * height;
        focus = Vector3.Lerp(focus, want, 1f - Mathf.Exp(-12f * dt));
        Quaternion r = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 dir = r * Vector3.back;
        float dist = distance;
        int mask = ~(1 << 2);
        if (Physics.SphereCast(focus, 0.3f, dir, out RaycastHit hit, distance, mask, QueryTriggerInteraction.Ignore))
            dist = Mathf.Max(1.2f, hit.distance - 0.1f);
        Vector3 pos = focus + dir * dist;
        if (shake > 0f)
        {
            pos += Random.insideUnitSphere * shake * 0.35f;
            shake = Mathf.MoveTowards(shake, 0f, 2.5f * dt);
        }
        transform.position = pos;
        transform.rotation = Quaternion.LookRotation(focus - pos);
    }
}
