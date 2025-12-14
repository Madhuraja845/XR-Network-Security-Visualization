using UnityEngine;
using TMPro;

public class NodeLabel : MonoBehaviour
{
    public string labelText = "NODE";

    [Header("Placement")]
    public float yOffset = 1.2f;

    [Header("Size (world text)")]
    public float fontSize = 120f;
    public float worldScale = 0.03f;

    [Header("Visibility Control")]
    public bool showOnlyOnHover = false;
    public bool hideIfFar = false;
    public float maxVisibleDistance = 25f;

    private TextMeshPro textObj;
    private Transform cam;
    private bool isHovered = false;

    void Start()
    {
        cam = Camera.main ? Camera.main.transform : null;

        // Create label GameObject
        GameObject go = new GameObject("Label");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, yOffset, 0f);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * worldScale;

        textObj = go.AddComponent<TextMeshPro>();
        textObj.text = labelText;

        // ✅ UPDATED API (no warning)
        textObj.textWrappingMode = TextWrappingModes.NoWrap;
        textObj.overflowMode = TextOverflowModes.Overflow;
        textObj.alignment = TextAlignmentOptions.Center;

        // Font + style
        if (textObj.font == null)
            textObj.font = TMP_Settings.defaultFontAsset;

        textObj.fontSize = fontSize;
        textObj.color = Color.white;
        textObj.fontStyle = FontStyles.Bold;

        textObj.outlineWidth = 0.2f;
        textObj.outlineColor = Color.black;

        // Render priority
        var mr = textObj.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sortingOrder = 500;
            mr.allowOcclusionWhenDynamic = false;
        }

        // Always face camera
        go.AddComponent<BillboardToCamera>();

        // Initial visibility
        textObj.enabled = !showOnlyOnHover;
    }

    void Update()
    {
        if (textObj == null) return;

        if (cam == null && Camera.main != null)
            cam = Camera.main.transform;

        if (hideIfFar && cam != null)
        {
            float d = Vector3.Distance(cam.position, transform.position);
            if (d > maxVisibleDistance)
            {
                textObj.enabled = false;
                return;
            }
        }

        textObj.enabled = showOnlyOnHover ? isHovered : true;
    }

    public void Show() => isHovered = true;
    public void Hide() => isHovered = false;

    public void SetText(string t)
    {
        labelText = t;
        if (textObj != null) textObj.text = t;
    }
}
