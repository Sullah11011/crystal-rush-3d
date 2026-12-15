using UnityEngine;

/// <summary>
/// Third-person character: camera-relative movement, sprint, jump + double jump,
/// coyote time, jump buffering, bounce pads, knockback and a blinking
/// invulnerability window after being hit.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class CRPlayer : MonoBehaviour
{
    [Header("Movement")]
    public float runSpeed = 7f;
    public float sprintSpeed = 10.5f;
    public float acceleration = 40f;
    public float airControl = 0.55f;
    public float turnSpeed = 14f;

    [Header("Jumping")]
    public float gravity = -26f;
    public float jumpSpeed = 10.5f;
    public float doubleJumpSpeed = 9f;
    public float coyoteTime = 0.12f;
    public float jumpBuffer = 0.12f;

    [HideInInspector] public Transform cam;
    [HideInInspector] public bool controlsEnabled;

    CharacterController cc;
    Transform model;
    Vector3 planarVel;
    float yVel;
    float lastGrounded = -10f, lastJumpPress = -10f;
    bool usedDoubleJump;
    bool playerJump; // true while rising from a player jump (can be cut short)
    float invulnerableUntil;
    Vector3 knockback;
    Renderer[] renderers;
    bool wasGrounded;
    Vector3 baseScale = Vector3.one;

    public bool Invulnerable => Time.time < invulnerableUntil;
    public bool Grounded => cc != null && cc.isGrounded;
    public Vector3 Center => transform.position + Vector3.up * 1f;
    public float VerticalVelocity => yVel;

    public static CRPlayer Create(Transform parent, Vector3 pos)
    {
        var root = new GameObject("Player");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.layer = 2; // Ignore Raycast: camera collision skips the player
        var cc = root.AddComponent<CharacterController>();
        cc.height = 2f; cc.radius = 0.45f; cc.center = new Vector3(0, 1f, 0);
        cc.stepOffset = 0.45f; cc.slopeLimit = 50f; cc.skinWidth = 0.05f;

        var model = new GameObject("Model").transform;
        model.SetParent(root.transform, false);
        var body = CRArt.Shape(PrimitiveType.Capsule, "Body", model, new Vector3(0, 1f, 0), new Vector3(0.9f, 1f, 0.9f), CRArt.Mat(CRArt.Hero, 0.55f), false);
        CRArt.Shape(PrimitiveType.Cube, "Visor", model, new Vector3(0, 1.45f, 0.36f), new Vector3(0.62f, 0.26f, 0.2f), CRArt.Mat(new Color(0.08f, 0.1f, 0.16f), 0.95f, new Color(0.1f, 0.5f, 0.9f)), false);
        CRArt.Shape(PrimitiveType.Cube, "Backpack", model, new Vector3(0, 1.05f, -0.43f), new Vector3(0.55f, 0.65f, 0.25f), CRArt.Mat(CRArt.HeroAccent, 0.4f), false);
        CRArt.Shape(PrimitiveType.Sphere, "Antenna", model, new Vector3(0.22f, 2.15f, 0f), new Vector3(0.16f, 0.16f, 0.16f), CRArt.Mat(CRArt.HeroAccent, 0.4f, CRArt.HeroAccent * 1.5f), false);
        foreach (Transform t in model) t.gameObject.layer = 2;
        body.layer = 2;
        return root.AddComponent<CRPlayer>();
    }

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        model = transform.Find("Model");
        renderers = GetComponentsInChildren<Renderer>();
        if (model != null) baseScale = model.localScale;
    }

    public void Teleport(Vector3 pos)
    {
        cc.enabled = false;
        transform.position = pos;
        cc.enabled = true;
        planarVel = Vector3.zero; yVel = 0; knockback = Vector3.zero;
    }

    public void Launch(float upSpeed)
    {
        yVel = upSpeed;
        usedDoubleJump = false;
        playerJump = false;
        Squash(new Vector3(0.75f, 1.35f, 0.75f));
    }

    public void Hit(Vector3 from, float iFrames = 1.6f)
    {
        Vector3 away = transform.position - from; away.y = 0;
        if (away.sqrMagnitude < 0.01f) away = -transform.forward;
        knockback = away.normalized * 11f;
        yVel = 7f;
        playerJump = false;
        invulnerableUntil = Time.time + iFrames;
    }

    public void GrantInvulnerability(float seconds) => invulnerableUntil = Time.time + seconds;

    void Update()
    {
        if (cc == null || !cc.enabled) return;
        float dt = Time.deltaTime;
        bool grounded = cc.isGrounded;
        if (grounded) { lastGrounded = Time.time; usedDoubleJump = false; }

        // Input relative to the camera's heading
        Vector2 input = controlsEnabled ? CRInput.Move : Vector2.zero;
        Vector3 fwd = cam != null ? cam.forward : Vector3.forward; fwd.y = 0; fwd.Normalize();
        Vector3 right = cam != null ? cam.right : Vector3.right; right.y = 0; right.Normalize();
        Vector3 wish = fwd * input.y + right * input.x;
        bool sprint = controlsEnabled && CRInput.Held(KeyCode.LeftShift);
        Vector3 target = wish * (sprint ? sprintSpeed : runSpeed);
        float accel = acceleration * (grounded ? 1f : airControl);
        planarVel = Vector3.MoveTowards(planarVel, target, accel * dt);

        // Jump (buffer + coyote time + one extra jump in the air)
        if (controlsEnabled && CRInput.Down(KeyCode.Space)) lastJumpPress = Time.time;
        bool buffered = Time.time - lastJumpPress <= jumpBuffer;
        if (buffered)
        {
            if (Time.time - lastGrounded <= coyoteTime && yVel <= 0.1f)
            {
                yVel = jumpSpeed; lastJumpPress = -10f; lastGrounded = -10f; playerJump = true;
                CRSfx.I?.Jump(); Squash(new Vector3(0.8f, 1.25f, 0.8f));
            }
            else if (!grounded && !usedDoubleJump && Time.time - lastGrounded > coyoteTime)
            {
                yVel = doubleJumpSpeed; usedDoubleJump = true; lastJumpPress = -10f; playerJump = true;
                CRSfx.I?.Jump(); Squash(new Vector3(0.8f, 1.2f, 0.8f));
                CRFx.Burst(transform.position + Vector3.up * 0.3f, CRArt.HeroAccent, 6, 3f);
            }
        }

        // Variable jump height: release early to cut the jump
        if (playerJump && yVel > 3f && !CRInput.Held(KeyCode.Space))
            yVel = Mathf.MoveTowards(yVel, 3f, 60f * dt);

        if (yVel <= 0f) playerJump = false;
        if (grounded && yVel < 0) yVel = -2f;
        yVel += gravity * dt;
        yVel = Mathf.Max(yVel, -40f);

        knockback = Vector3.MoveTowards(knockback, Vector3.zero, 18f * dt);
        Vector3 motion = (planarVel + knockback) * dt + Vector3.up * yVel * dt;
        var flags = cc.Move(motion);
        if ((flags & CollisionFlags.Above) != 0 && yVel > 0) yVel = 0;

        // Landing squash
        if (!wasGrounded && cc.isGrounded && yVel < -1f) Squash(new Vector3(1.25f, 0.75f, 1.25f));
        wasGrounded = cc.isGrounded;

        // Face movement direction
        Vector3 face = planarVel; face.y = 0;
        if (face.sqrMagnitude > 0.2f && model != null)
            model.rotation = Quaternion.Slerp(model.rotation, Quaternion.LookRotation(face), turnSpeed * dt);

        // Squash recovery + idle bob
        if (model != null)
        {
            model.localScale = Vector3.Lerp(model.localScale, baseScale, 12f * dt);
            bool blink = Invulnerable && Mathf.Repeat(Time.time * 12f, 1f) < 0.5f;
            foreach (var r in renderers) if (r != null) r.enabled = !blink;
        }
    }

    void Squash(Vector3 s) { if (model != null) model.localScale = s; }
}
