using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds coloured materials and primitive shapes at runtime, using whatever
/// render pipeline the project has (URP Lit, or Standard on Built-in).
/// </summary>
public static class CRArt
{
    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
    static Shader litShader;

    static Shader Lit
    {
        get
        {
            if (litShader != null) return litShader;
            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp != null && rp.defaultMaterial != null) litShader = rp.defaultMaterial.shader;
            if (litShader == null) litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");
            if (litShader == null) Debug.LogError("[CrystalRush] No lit shader found.");
            return litShader;
        }
    }

    public static Material Mat(Color c, float smooth = 0.3f, Color? emission = null, float metallic = 0f)
    {
        string key = ColorUtility.ToHtmlStringRGBA(c) + smooth + (emission.HasValue ? ColorUtility.ToHtmlStringRGBA(emission.Value) : "-") + metallic;
        if (cache.TryGetValue(key, out var m) && m != null) return m;
        m = new Material(Lit);
        m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (emission.HasValue && m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", emission.Value);
        }
        cache[key] = m;
        return m;
    }

    public static GameObject Shape(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider = true)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider) Object.Destroy(go.GetComponent<Collider>());
        else if (type == PrimitiveType.Cylinder)
        {
            // The built-in cylinder uses a capsule collider, which is wrong for wide flat discs
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
        }
        return go;
    }

    // Palette
    public static readonly Color Grass = new Color(0.36f, 0.68f, 0.33f);
    public static readonly Color GrassDark = new Color(0.27f, 0.52f, 0.27f);
    public static readonly Color Dirt = new Color(0.55f, 0.40f, 0.27f);
    public static readonly Color Stone = new Color(0.62f, 0.64f, 0.70f);
    public static readonly Color StoneDark = new Color(0.42f, 0.44f, 0.52f);
    public static readonly Color Wood = new Color(0.47f, 0.32f, 0.20f);
    public static readonly Color Leaf = new Color(0.22f, 0.58f, 0.36f);
    public static readonly Color Hero = new Color(0.20f, 0.55f, 1.00f);
    public static readonly Color HeroAccent = new Color(1.00f, 0.85f, 0.25f);
    public static readonly Color Crystal = new Color(0.30f, 0.95f, 1.00f);
    public static readonly Color CrystalGold = new Color(1.00f, 0.80f, 0.20f);
    public static readonly Color Enemy = new Color(0.90f, 0.20f, 0.25f);
    public static readonly Color Pad = new Color(1.00f, 0.75f, 0.10f);
    public static readonly Color Water = new Color(0.20f, 0.45f, 0.75f, 1f);
}
