using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// One input entry point for Crystal Rush. Works with the classic Input Manager,
/// the new Input System, or "Both" - whatever the project is set to.
/// </summary>
public static class CRInput
{
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
    static Key ToKey(KeyCode k)
    {
        switch (k)
        {
            case KeyCode.W: return Key.W;
            case KeyCode.A: return Key.A;
            case KeyCode.S: return Key.S;
            case KeyCode.D: return Key.D;
            case KeyCode.Q: return Key.Q;
            case KeyCode.E: return Key.E;
            case KeyCode.R: return Key.R;
            case KeyCode.Space: return Key.Space;
            case KeyCode.LeftShift: return Key.LeftShift;
            case KeyCode.Escape: return Key.Escape;
            case KeyCode.Return: return Key.Enter;
            case KeyCode.UpArrow: return Key.UpArrow;
            case KeyCode.DownArrow: return Key.DownArrow;
            case KeyCode.LeftArrow: return Key.LeftArrow;
            case KeyCode.RightArrow: return Key.RightArrow;
            default: return Key.None;
        }
    }
#endif

    public static bool Held(KeyCode k)
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(k);
#elif ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current; var key = ToKey(k);
        return kb != null && key != Key.None && kb[key].isPressed;
#else
        return false;
#endif
    }

    public static bool Down(KeyCode k)
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(k);
#elif ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current; var key = ToKey(k);
        return kb != null && key != Key.None && kb[key].wasPressedThisFrame;
#else
        return false;
#endif
    }

    /// <summary>Mouse movement this frame, in pixels-ish units.</summary>
    public static Vector2 MouseDelta
    {
        get
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f;
#elif ENABLE_INPUT_SYSTEM
            return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
#else
            return Vector2.zero;
#endif
        }
    }

    public static float Scroll
    {
        get
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.mouseScrollDelta.y;
#elif ENABLE_INPUT_SYSTEM
            return Mouse.current != null ? Mouse.current.scroll.ReadValue().y / 120f : 0f;
#else
            return 0f;
#endif
        }
    }

    public static bool Click()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButtonDown(0);
#elif ENABLE_INPUT_SYSTEM
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return false;
#endif
    }

    /// <summary>WASD / arrows as a -1..1 vector (x = right, y = forward).</summary>
    public static Vector2 Move
    {
        get
        {
            float x = 0, y = 0;
            if (Held(KeyCode.A) || Held(KeyCode.LeftArrow)) x -= 1;
            if (Held(KeyCode.D) || Held(KeyCode.RightArrow)) x += 1;
            if (Held(KeyCode.S) || Held(KeyCode.DownArrow)) y -= 1;
            if (Held(KeyCode.W) || Held(KeyCode.UpArrow)) y += 1;
            var v = new Vector2(x, y);
            return v.sqrMagnitude > 1 ? v.normalized : v;
        }
    }
}
