using System.Collections.Generic;
using UnityEngine;

public class AttackDetector : MonoBehaviour
{
    public PacketLoader loader;
    public NodeGenerator nodeGenerator;

    [Header("Detection thresholds (tune for your dataset)")]
    public int portScanUniqueDstThreshold = 8;  // src -> many dst
    public int dosPacketThreshold = 25;         // many packets to one dst
    public int windowSize = 50;                 // sliding window by packet count

    [Header("Highlight Colors")]
    public Color attackerColor = Color.red;
    public Color victimColor = new Color(1f, 0f, 1f); // magenta

    private HashSet<string> suspectedAttackers = new HashSet<string>();
    private HashSet<string> suspectedVictims = new HashSet<string>();

    void Start()
    {
        if (loader == null || nodeGenerator == null)
        {
            Debug.LogError("AttackDetector: missing references!");
            return;
        }

        DetectAttacks();
        HighlightNodes();
        Debug.Log($"AttackDetector: attackers={suspectedAttackers.Count}, victims={suspectedVictims.Count}");
    }

    void DetectAttacks()
    {
        // Sliding window over packets (simple + fast)
        for (int start = 0; start < loader.packets.Count; start += windowSize)
        {
            int end = Mathf.Min(start + windowSize, loader.packets.Count);

            // For port-scan style: src -> set of unique dst
            Dictionary<string, HashSet<string>> srcToUniqueDst = new Dictionary<string, HashSet<string>>();

            // For DoS style: dst -> packet count
            Dictionary<string, int> dstCounts = new Dictionary<string, int>();

            for (int i = start; i < end; i++)
            {
                var pkt = loader.packets[i];
                if (string.IsNullOrEmpty(pkt.src) || string.IsNullOrEmpty(pkt.dst)) continue;

                if (!srcToUniqueDst.ContainsKey(pkt.src))
                    srcToUniqueDst[pkt.src] = new HashSet<string>();

                srcToUniqueDst[pkt.src].Add(pkt.dst);

                if (!dstCounts.ContainsKey(pkt.dst))
                    dstCounts[pkt.dst] = 0;

                dstCounts[pkt.dst]++;
            }

            // Flag port-scan-like sources
            foreach (var kv in srcToUniqueDst)
            {
                if (kv.Value.Count >= portScanUniqueDstThreshold)
                    suspectedAttackers.Add(kv.Key);
            }

            // Flag DoS-like victims
            foreach (var kv in dstCounts)
            {
                if (kv.Value >= dosPacketThreshold)
                    suspectedVictims.Add(kv.Key);
            }
        }
    }

    void HighlightNodes()
    {
        // attacker highlight
        foreach (var ip in suspectedAttackers)
        {
            if (nodeGenerator.TryGetNode(ip, out var node))
                ApplyGlow(node, attackerColor, 3.0f);
        }

        // victim highlight
        foreach (var ip in suspectedVictims)
        {
            if (nodeGenerator.TryGetNode(ip, out var node))
                ApplyGlow(node, victimColor, 3.0f);
        }
    }

    void ApplyGlow(GameObject node, Color c, float intensity)
    {
        var renderer = node.GetComponent<Renderer>();
        if (renderer == null) return;

        var mat = renderer.material;

        // URP or Standard compatibility
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", c);
        else if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", c);

        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", c * intensity);
        }
    }

    // Expose these so PacketAnimator can query them
    public bool IsSuspectedAttacker(string ip) => suspectedAttackers.Contains(ip);
    public bool IsSuspectedVictim(string ip) => suspectedVictims.Contains(ip);
}
