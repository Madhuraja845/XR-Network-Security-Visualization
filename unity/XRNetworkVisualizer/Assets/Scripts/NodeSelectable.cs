using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class NodeSelectable : MonoBehaviour
{
    [HideInInspector]
    public string ip;

    private Renderer rend;
    private Material mat;

    private Color baseColor = Color.white;

    void Awake()
    {
        rend = GetComponent<Renderer>();

        // IMPORTANT: instance material (safe for per-node emission)
        mat = rend.material;

        // capture initial color
        if (mat.HasProperty("_BaseColor"))
            baseColor = mat.GetColor("_BaseColor");
        else if (mat.HasProperty("_Color"))
            baseColor = mat.GetColor("_Color");

        ApplyColor(baseColor);
    }

    // ✅ FIXED NAME (matches NodeGenerator)
    public void SetIp(string value)
    {
        ip = value;
    }

    public void SetBaseColor(Color c)
    {
        baseColor = c;
        ApplyColor(baseColor);
    }

    // ===== XR / Hover states =====

    public void HoverOn()
    {
        ApplyEmission(1.5f);   // subtle XR-friendly glow
    }

    public void HoverOff()
    {
        ApplyEmission(0.8f);
    }

    public void SelectOn()
    {
        ApplyEmission(2.2f);   // clear but not blinding
    }

    public void SelectOff()
    {
        ApplyEmission(0.8f);
    }

    // ===== Internals =====

    void ApplyColor(Color c)
    {
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", c);
        else if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", c);

        ApplyEmission(0.8f);
    }

    void ApplyEmission(float intensity)
    {
        if (!mat.HasProperty("_EmissionColor")) return;

        Color c =
            mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") :
            mat.HasProperty("_Color") ? mat.GetColor("_Color") :
            Color.white;

        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", c * intensity);
    }
}
