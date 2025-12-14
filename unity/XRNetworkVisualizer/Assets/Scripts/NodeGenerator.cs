using System.Collections.Generic;
using UnityEngine;

public class NodeGenerator : MonoBehaviour
{
    public GameObject nodePrefab;
    public PacketLoader loader;

    [Header("Base Radius")]
    public float radius = 8f;

    [Header("Visual")]
    public float nodeScale = 0.25f;   // base node size (small)

    private Dictionary<string, GameObject> nodes = new Dictionary<string, GameObject>();
    private List<string> ipList = new List<string>();

    [Header("Adaptive Ring Spacing")]
    public float radiusPerNode = 0.12f;   // expands radius as node count grows
    public float maxAutoRadius = 35f;     // cap so it doesn’t explode

    [Header("Multi-Ring Layout")]
    [Tooltip("Max nodes allowed in a single ring before spilling into a second ring.")]
    public int maxNodesPerRing = 28;

    [Tooltip("Distance between rings (ring 0 radius + ringGap, ring 1 radius + ringGap, etc.)")]
    public float ringGap = 2.5f;

    [Tooltip("If true, makes a perfect circle (recommended). If false, uses ellipse style.")]
    public bool perfectCircle = true;

    [Tooltip("Only used if perfectCircle = false. Smaller value squashes Y.")]
    public float yScale = 0.5f;

    [Header("Node Colors")]
    public Color localNodeColor = new Color(0.2f, 0.8f, 1f);    // cyan
    public Color publicNodeColor = new Color(0.6f, 0.6f, 0.6f); // gray
    public Color attackerColor = Color.red;
    public Color victimColor = new Color(1f, 0.5f, 0.1f);       // orange

    void Start()
    {
        if (loader == null)
        {
            Debug.LogError("NodeGenerator: loader reference is missing!");
            return;
        }

        // Collect unique IPs (src + dst)
        foreach (var packet in loader.packets)
        {
            AddIp(packet.src);
            AddIp(packet.dst);
        }

        // Create nodes at origin (layout will place them cleanly)
        for (int i = 0; i < ipList.Count; i++)
        {
            string ip = ipList[i];

            GameObject node = Instantiate(nodePrefab, Vector3.zero, Quaternion.identity);
            node.name = ip;
            node.transform.localScale = Vector3.one * nodeScale;

            // ✅ Attach label + hover
            SigAttachHelpers(node, ip);

            // ✅ Attach NodeSelectable (for ray hover panel)
            var sel = node.GetComponent<NodeSelectable>();
            if (sel == null) sel = node.AddComponent<NodeSelectable>();
            sel.SetIp(ip);

            nodes[ip] = node;

            // colorful per-IP
            SetNodeColor(ip, ColorFromIp(ip));
        }

        RelayoutCircle();
    }

    void AddIp(string ip)
    {
        if (string.IsNullOrEmpty(ip)) return;
        if (nodes.ContainsKey(ip)) return;
        if (ipList.Contains(ip)) return;

        ipList.Add(ip);
    }

    public bool TryGetNode(string ip, out GameObject node)
    {
        return nodes.TryGetValue(ip, out node);
    }

    public void CreateNodeIfMissingRuntime(string ip)
    {
        if (string.IsNullOrEmpty(ip)) return;
        if (nodes.ContainsKey(ip)) return;

        if (!ipList.Contains(ip))
            ipList.Add(ip);

        GameObject node = Instantiate(nodePrefab, Vector3.zero, Quaternion.identity);
        node.name = ip;
        node.transform.localScale = Vector3.one * nodeScale;

        nodes[ip] = node;

        // Attach label/hover once
        AddLabel(node, node.name);

        // ✅ Attach NodeSelectable (for ray hover panel)
        var sel = node.GetComponent<NodeSelectable>();
        if (sel == null) sel = node.AddComponent<NodeSelectable>();
        sel.SetIp(ip);

        // per-IP color
        SetNodeColor(ip, ColorFromIp(ip));

        // Force clean ring after adding
        RelayoutCircle();
    }

    void AddLabel(GameObject node, string text)
    {
        if (node.GetComponent<NodeLabel>() == null)
        {
            var lbl = node.AddComponent<NodeLabel>();
            lbl.labelText = text;
        }

        if (node.GetComponent<NodeHoverHighlight>() == null)
        {
            node.AddComponent<NodeHoverHighlight>();
        }
    }

    void SigAttachHelpers(GameObject node, string ip)
    {
        // keep your existing behavior: add label and hover
        AddLabel(node, ip);
    }

    public int NodeCount => nodes.Count;

    public void SetNodeColor(string ip, Color color)
    {
        if (string.IsNullOrEmpty(ip)) return;
        if (!nodes.TryGetValue(ip, out var node) || node == null) return;

        var renderer = node.GetComponent<Renderer>();
        if (renderer == null) return;

        var mat = renderer.material;

        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        else if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);

        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 0.8f);
        }
    }

    Color ColorFromIp(string ip)
    {
        int hash = ip.GetHashCode();

        float h = Mathf.Abs(hash % 360) / 360f;   // Hue
        float s = 0.75f;                          // Saturation
        float v = 0.9f;                           // Brightness

        return Color.HSVToRGB(h, s, v);
    }

    public void SetNodeIntensity(string ip, float intensity)
    {
        if (string.IsNullOrEmpty(ip)) return;
        if (!nodes.TryGetValue(ip, out var node) || node == null) return;

        var r = node.GetComponent<Renderer>();
        if (r == null) return;

        var mat = r.material;

        if (mat.HasProperty("_EmissionColor"))
        {
            Color baseColor =
                mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") :
                mat.HasProperty("_Color") ? mat.GetColor("_Color") :
                Color.white;

            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", baseColor * Mathf.Clamp(intensity, 0.8f, 3f));
        }
    }

    // ✅ CLEAN multi-ring layout
    void RelayoutCircle()
    {
        int n = ipList.Count;
        if (n == 0) return;

        // how many rings needed?
        int ringCount = Mathf.CeilToInt(n / (float)Mathf.Max(1, maxNodesPerRing));

        // base radius grows with node count (but capped)
        float baseR = Mathf.Min(maxAutoRadius, radius + (n * radiusPerNode));

        int index = 0;

        for (int ring = 0; ring < ringCount; ring++)
        {
            int remaining = n - index;
            int countInThisRing = Mathf.Min(maxNodesPerRing, remaining);

            float r = baseR + (ring * ringGap);

            for (int i = 0; i < countInThisRing; i++)
            {
                string ip = ipList[index];
                index++;

                if (!nodes.TryGetValue(ip, out var node) || node == null) continue;

                float angle = (2f * Mathf.PI * i) / countInThisRing;

                float x = Mathf.Cos(angle) * r;
                float y = Mathf.Sin(angle) * r;

                // ✅ perfect circle by default
                if (!perfectCircle)
                    y *= yScale;

                node.transform.position = new Vector3(x, y, 0f);
            }
        }
    }

    public void LerpNodeScale(string ip, float targetScale, float lerpSpeed)
    {
        if (string.IsNullOrEmpty(ip)) return;
        if (!nodes.TryGetValue(ip, out var node) || node == null) return;

        float minScale = nodeScale;
        float maxScale = nodeScale * 1.4f;
        targetScale = Mathf.Clamp(targetScale, minScale, maxScale);

        float current = node.transform.localScale.x;
        float next = Mathf.Lerp(current, targetScale, Time.deltaTime * Mathf.Max(0.0001f, lerpSpeed));
        node.transform.localScale = Vector3.one * next;
    }
}
