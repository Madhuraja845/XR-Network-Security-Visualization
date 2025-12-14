using TMPro;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class NodeHoverHighlight : MonoBehaviour
{
    [Header("Hover Visuals")]
    public float hoverScaleMultiplier = 1.15f;
    public Color hoverColor = Color.cyan;
    public float hoverEmissionIntensity = 3.0f;

    private Vector3 baseScale;
    private Renderer rend;
    private Material matInstance;

    private TextMeshPro label;
    private Color labelBaseColor;

    void Awake()
    {
        baseScale = transform.localScale;

        rend = GetComponent<Renderer>();
        if (rend != null)
        {
            // Important: use a unique instance per node
            matInstance = rend.material;
        }

        // Find label (created as child by NodeLabel)
        label = GetComponentInChildren<TextMeshPro>(true);
        if (label != null) labelBaseColor = label.color;
    }

    void OnMouseEnter()
    {
        transform.localScale = baseScale * hoverScaleMultiplier;

        if (matInstance != null)
        {
            // Keep original base color if possible, just add glow + tint
            if (matInstance.HasProperty("_BaseColor"))
                matInstance.SetColor("_BaseColor", hoverColor);
            else if (matInstance.HasProperty("_Color"))
                matInstance.SetColor("_Color", hoverColor);

            if (matInstance.HasProperty("_EmissionColor"))
            {
                matInstance.EnableKeyword("_EMISSION");
                matInstance.SetColor("_EmissionColor", hoverColor * hoverEmissionIntensity);
            }
        }

        if (label != null)
        {
            label.color = Color.white;
            label.fontStyle = FontStyles.Bold;
        }
    }

    void OnMouseExit()
    {
        transform.localScale = baseScale;

        // Optional: revert node color to neutral gray so labels remain clear
        // If you already have different node colors, tell me and I’ll revert to the original color instead.
        if (matInstance != null)
        {
            Color baseC = Color.gray;

            if (matInstance.HasProperty("_BaseColor"))
                matInstance.SetColor("_BaseColor", baseC);
            else if (matInstance.HasProperty("_Color"))
                matInstance.SetColor("_Color", baseC);

            if (matInstance.HasProperty("_EmissionColor"))
            {
                matInstance.EnableKeyword("_EMISSION");
                matInstance.SetColor("_EmissionColor", Color.black);
            }
        }

        if (label != null)
        {
            label.color = labelBaseColor;
            label.fontStyle = FontStyles.Bold;
        }
    }
}
