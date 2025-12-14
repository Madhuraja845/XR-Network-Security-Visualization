using System.Collections.Generic;
using UnityEngine;

public class RealtimeAttackDetector : MonoBehaviour
{
    [Header("References")]
    public NodeGenerator nodeGenerator;

    [Header("Sliding Window")]
    public int windowSize = 300;          // keep last N packets
    public float analysisInterval = 0.5f; // seconds

    [Header("Thresholds (tune)")]
    public int scanUniqueDstThreshold = 10; // src -> >= N unique dst within window
    public int dosCountThreshold = 60;      // dst receives >= N packets within window

    [Header("Highlight")]
    public Color attackerColor = Color.red;
    public Color victimColor = new Color(1f, 0f, 1f);  // magenta
    public float glowIntensity = 3.0f;
    public float pulseSpeed = 3.0f;

    // store last N packets
    private readonly Queue<(string src, string dst)> window = new Queue<(string, string)>();

    // results
    private readonly HashSet<string> attackers = new HashSet<string>();
    private readonly HashSet<string> victims = new HashSet<string>();

    // baseline node colors so we can revert if needed
    private readonly Dictionary<string, Color> baseNodeColors = new Dictionary<string, Color>();

    void Start()
    {
        if (nodeGenerator == null)
        {
            Debug.LogError("RealtimeAttackDetector: nodeGenerator not set!");
            enabled = false;
            return;
        }

        InvokeRepeating(nameof(Analyze), analysisInterval, analysisInterval);
    }

    // called by UdpPacketReceiver each time a packet arrives (after normalization)
    public void Push(string src, string dst)
    {
        if (string.IsNullOrEmpty(src) || string.IsNullOrEmpty(dst)) return;

        window.Enqueue((src, dst));
        while (window.Count > windowSize)
            window.Dequeue();
    }

    void Analyze()
    {
        attackers.Clear();
        victims.Clear();

        // src -> unique dst set
        Dictionary<string, HashSet<string>> srcToUniqueDst = new Dictionary<string, HashSet<string>>();
        // dst -> count
        Dictionary<string, int> dstCounts = new Dictionary<string, int>();

        foreach (var (src, dst) in window)
        {
            if (!srcToUniqueDst.ContainsKey(src))
                srcToUniqueDst[src] = new HashSet<string>();
            srcToUniqueDst[src].Add(dst);

            if (!dstCounts.ContainsKey(dst))
                dstCounts[dst] = 0;
            dstCounts[dst]++;
        }

        foreach (var kv in srcToUniqueDst)
        {
            if (kv.Value.Count >= scanUniqueDstThreshold)
                attackers.Add(kv.Key);
        }

        foreach (var kv in dstCounts)
        {
            if (kv.Value >= dosCountThreshold)
                victims.Add(kv.Key);
        }

        ApplyHighlights();
    }

    void ApplyHighlights()
    {
        // We will apply pulsing glow each frame via Update(), but we also want to
        // set baseline colors once.
        foreach (var ip in attackers)
            EnsureNodeHasBaseline(ip);

        foreach (var ip in victims)
            EnsureNodeHasBaseline(ip);
    }

    void EnsureNodeHasBaseline(string ip)
    {
        if (baseNodeColors.ContainsKey(ip)) return;

        if (nodeGenerator.TryGetNode(ip, out var node))
        {
            var r = node.GetComponent<Renderer>();
            if (r != null)
            {
                var mat = r.material;
                Color c = Color.gray;

                if (mat.HasProperty("_BaseColor")) c = mat.GetColor("_BaseColor");
                else if (mat.HasProperty("_Color")) c = mat.GetColor("_Color");

                baseNodeColors[ip] = c;
            }
        }
    }

    void Update()
    {
        // pulse attackers/victims continuously
        float pulse = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f; // 0..1
        float intensity = Mathf.Lerp(1.2f, glowIntensity, pulse);

        // Apply attacker pulse
        foreach (var ip in attackers)
        {
            if (nodeGenerator.TryGetNode(ip, out var node))
                ApplyGlow(node, attackerColor, intensity);
        }

        // Apply victim pulse
        foreach (var ip in victims)
        {
            if (nodeGenerator.TryGetNode(ip, out var node))
                ApplyGlow(node, victimColor, intensity);
        }
    }

    void ApplyGlow(GameObject node, Color c, float intensity)
    {
        var r = node.GetComponent<Renderer>();
        if (r == null) return;

        var mat = r.material;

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

    public bool IsAttacker(string ip) => attackers.Contains(ip);
    public bool IsVictim(string ip) => victims.Contains(ip);
}
