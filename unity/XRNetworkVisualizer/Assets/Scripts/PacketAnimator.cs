using System.Collections;
using UnityEngine;

public class PacketAnimator : MonoBehaviour
{
    public PacketLoader loader;
    public NodeGenerator nodeGenerator;
    public GameObject packetPrefab;

    // NEW: attack highlighting
    public AttackDetector detector;

    [Header("Playback")]
    [Range(0.05f, 3f)]
    public float packetTravelTime = 1.0f;   // seconds to go from src->dst
    public float spawnInterval = 0.05f;     // seconds between spawns

    [Header("Visual")]
    public float packetScale = 0.18f;       // size of moving packets
    public float zOffset = -0.2f;           // bring packets slightly forward

    [Header("Suspicious Packet Boost")]
    public float suspiciousScaleMultiplier = 1.6f;
    public float suspiciousEmissionMultiplier = 5.0f;

    void Start()
    {
        if (loader == null || nodeGenerator == null || packetPrefab == null)
        {
            Debug.LogError("PacketAnimator: missing references (loader/nodeGenerator/packetPrefab).");
            return;
        }

        if (detector == null)
        {
            Debug.LogWarning("PacketAnimator: detector not set (attack highlighting disabled).");
        }

        Debug.Log($"PacketAnimator: starting playback of {loader.packets.Count} packets");
        StartCoroutine(PlayPackets());
    }

    IEnumerator PlayPackets()
    {
        foreach (var pkt in loader.packets)
        {
            if (!nodeGenerator.TryGetNode(pkt.src, out var srcNode)) { yield return null; continue; }
            if (!nodeGenerator.TryGetNode(pkt.dst, out var dstNode)) { yield return null; continue; }

            // Spawn packet object
            GameObject p = Instantiate(packetPrefab, srcNode.transform.position, Quaternion.identity, this.transform);
            p.name = $"Packet {pkt.proto} {pkt.src}->{pkt.dst}";
            p.transform.localScale = Vector3.one * packetScale;

            // Color by protocol (bright + emission)
            ApplyProtocolColor(p, pkt.proto);

            // NEW: boost suspicious flows
            bool suspicious = false;
            if (detector != null)
            {
                suspicious = detector.IsSuspectedAttacker(pkt.src) || detector.IsSuspectedVictim(pkt.dst);
            }

            if (suspicious)
            {
                p.transform.localScale *= suspiciousScaleMultiplier;

                var r = p.GetComponent<Renderer>();
                if (r != null)
                {
                    var mat = r.material;

                    // add extra glow on top
                    if (mat.HasProperty("_EmissionColor"))
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", Color.white * suspiciousEmissionMultiplier);
                    }
                }
            }

            // Move it
            StartCoroutine(MovePacket(p, srcNode.transform.position, dstNode.transform.position));

            yield return new WaitForSeconds(spawnInterval);
        }
    }

    void ApplyProtocolColor(GameObject p, string protoRaw)
    {
        var renderer = p.GetComponent<Renderer>();
        if (renderer == null) return;

        string proto = (protoRaw ?? "").ToUpperInvariant();
        Color c;

        if (proto.Contains("TCP"))       c = Color.blue;
        else if (proto.Contains("UDP"))  c = Color.green;
        else if (proto.Contains("DNS"))  c = Color.yellow;
        else                             c = Color.red;

        // URP Lit uses _BaseColor, Standard often uses _Color
        var mat = renderer.material;

        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", c);
        else if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", c);

        // Make it glow (works if shader supports emission)
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", c * 2.5f);
        }
    }

    IEnumerator MovePacket(GameObject p, Vector3 start, Vector3 end)
    {
        float t = 0f;

        // keep Z consistent so packet doesn't get hidden inside nodes
        start.z = zOffset;
        end.z = zOffset;

        while (t < 1f && p != null)
        {
            t += Time.deltaTime / Mathf.Max(0.0001f, packetTravelTime);
            p.transform.position = Vector3.Lerp(start, end, t);
            yield return null;
        }

        if (p != null) Destroy(p);
    }
}
