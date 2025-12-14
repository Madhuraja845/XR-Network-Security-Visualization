using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class LivePacket
{
    public double time;
    public string src;
    public string dst;
    public string proto;
}

public class UdpPacketReceiver : MonoBehaviour
{
    [Header("UDP Settings")]
    public int listenPort = 5055;

    [Header("Scene References")]
    public NodeGenerator nodeGenerator;
    public GameObject packetPrefab;

    [Header("Optional Performance")]
    public PacketPool packetPool;

    [Header("Realtime Attack Detection")]
    public RealtimeAttackDetector realtimeDetector;

    [Header("Playback")]
    public float packetTravelTime = 0.8f;
    public float spawnScale = 0.18f;
    public float zOffset = -0.2f;

    [Header("Suspicious Packet Visuals")]
    public float suspiciousScaleMultiplier = 1.1f;
    public float suspiciousEmissionMultiplier = 5.0f;

    // ✅ HUD stats
    public int TotalPacketsRendered { get; private set; } = 0;

    public int CurrentQueueSize
    {
        get
        {
            lock (queueLock)
            {
                return queue.Count;
            }
        }
    }

    [Header("Queue Control")]
    public int maxPerFrame = 200;
    public int maxQueueSize = 5000;

    [Header("Public IP Control")]
    public int maxPublicNodes = 10;
    private Dictionary<string, int> publicIpCounts = new Dictionary<string, int>();

    // ================================
    // ✅ Node Traffic Scaling (SMALL!)
    // ================================
    [Header("Node Traffic Scaling (Small Nodes)")]
    [Tooltip("How much bigger a hot node can get vs base size. 1.35 = 35% larger.")]
    public float maxScaleMultiplier = 1.35f;

    [Tooltip("Smoothness of resizing.")]
    public float scaleLerpSpeed = 8.0f;

    [Tooltip("How fast traffic score decays (higher = shrinks faster).")]
    public float trafficDecayPerSecond = 6.0f;

    [Tooltip("How much each packet increases traffic score.")]
    public float trafficBoostPerPacket = 1.0f;

    // traffic score per IP
    private Dictionary<string, float> nodeTraffic = new Dictionary<string, float>();

    private UdpClient udpClient;
    private Thread recvThread;
    private volatile bool running = false;

    // thread-safe queue
    private readonly Queue<LivePacket> queue = new Queue<LivePacket>();
    private readonly object queueLock = new object();

    void Start()
    {
        Application.runInBackground = true;

        if (nodeGenerator == null || packetPrefab == null)
        {
            Debug.LogError("UdpPacketReceiver: missing nodeGenerator or packetPrefab reference!");
            return;
        }

        if (packetPool == null)
            Debug.LogWarning("UdpPacketReceiver: packetPool not set (will instantiate/destroy).");

        if (realtimeDetector == null)
            Debug.LogWarning("UdpPacketReceiver: realtimeDetector not set (live attack detection disabled).");

        try
        {
            udpClient = new UdpClient(listenPort);
        }
        catch (Exception e)
        {
            Debug.LogError("UdpPacketReceiver: failed to bind UDP port " + listenPort + " : " + e.Message);
            return;
        }

        running = true;
        recvThread = new Thread(ReceiveLoop);
        recvThread.IsBackground = true;
        recvThread.Start();

        Debug.Log("UdpPacketReceiver: Listening on UDP port " + listenPort);
    }

    void Update()
    {
        int processed = 0;

        while (processed < maxPerFrame)
        {
            LivePacket pkt = null;

            lock (queueLock)
            {
                if (queue.Count > 0)
                    pkt = queue.Dequeue();
            }

            if (pkt == null) break;

            RenderPacket(pkt);
            processed++;
        }

        UpdateNodeScales();
    }

    void RenderPacket(LivePacket pkt)
    {
        // normalize (LAN + limited public IPs + INTERNET)
        pkt.src = NormalizeIpSmart(pkt.src);
        pkt.dst = NormalizeIpSmart(pkt.dst);

        if (string.IsNullOrEmpty(pkt.src) || string.IsNullOrEmpty(pkt.dst)) return;

        // traffic score for scaling
        AddTraffic(pkt.src);
        AddTraffic(pkt.dst);

        // feed detector
        if (realtimeDetector != null)
            realtimeDetector.Push(pkt.src, pkt.dst);

        // create nodes dynamically
        nodeGenerator.CreateNodeIfMissingRuntime(pkt.src);
        nodeGenerator.CreateNodeIfMissingRuntime(pkt.dst);

        // ✅ DEFAULT node colors (local vs public/internet)
        // If dst/src becomes "INTERNET", it will get the public color.
        if (nodeGenerator != null)
        {
            bool srcLocal = IsLocalIp(pkt.src);
            bool dstLocal = IsLocalIp(pkt.dst);

            nodeGenerator.SetNodeColor(pkt.src, srcLocal ? nodeGenerator.localNodeColor : nodeGenerator.publicNodeColor);
            nodeGenerator.SetNodeColor(pkt.dst, dstLocal ? nodeGenerator.localNodeColor : nodeGenerator.publicNodeColor);
        }

        if (!nodeGenerator.TryGetNode(pkt.src, out var srcNode)) return;
        if (!nodeGenerator.TryGetNode(pkt.dst, out var dstNode)) return;

        // spawn packet
        GameObject p = (packetPool != null)
            ? packetPool.Get(srcNode.transform.position)
            : Instantiate(packetPrefab, srcNode.transform.position, Quaternion.identity, this.transform);

        p.transform.SetParent(this.transform, true);
        p.transform.localScale = Vector3.one * spawnScale;
        p.name = $"LIVE {pkt.proto} {pkt.src}->{pkt.dst}";

        ApplyProtocolColor(p, pkt.proto);

        // suspicious highlight (packet only)
        bool suspicious = false;
        if (realtimeDetector != null)
            suspicious = realtimeDetector.IsAttacker(pkt.src) || realtimeDetector.IsVictim(pkt.dst);

        // ✅ OVERRIDE node colors for attackers/victims
        if (realtimeDetector != null && nodeGenerator != null)
        {
            if (realtimeDetector.IsAttacker(pkt.src))
                nodeGenerator.SetNodeColor(pkt.src, nodeGenerator.attackerColor);

            if (realtimeDetector.IsVictim(pkt.dst))
                nodeGenerator.SetNodeColor(pkt.dst, nodeGenerator.victimColor);
        }

        if (suspicious)
        {
            p.transform.localScale *= suspiciousScaleMultiplier;

            var r = p.GetComponent<Renderer>();
            if (r != null)
            {
                var mat = r.material;
                if (mat.HasProperty("_EmissionColor"))
                {
                    string proto = (pkt.proto ?? "").ToUpperInvariant();
                    Color c;

                    if (proto.Contains("TCP")) c = Color.blue;
                    else if (proto.Contains("UDP")) c = Color.green;
                    else if (proto.Contains("DNS")) c = Color.yellow;
                    else c = Color.red;

                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", c * suspiciousEmissionMultiplier);
                }
            }
        }

        // ✅ HUD counter increment
        TotalPacketsRendered++;

        StartCoroutine(MovePacket(p, srcNode.transform.position, dstNode.transform.position));
    }

    void AddTraffic(string ip)
    {
        if (string.IsNullOrEmpty(ip)) return;

        if (!nodeTraffic.ContainsKey(ip))
            nodeTraffic[ip] = 0f;

        nodeTraffic[ip] += trafficBoostPerPacket;
    }

    void UpdateNodeScales()
    {
        if (nodeGenerator == null) return;

        // base = whatever NodeGenerator says
        float baseScale = Mathf.Max(0.01f, nodeGenerator.nodeScale);
        float maxScale = baseScale * Mathf.Max(1.0f, maxScaleMultiplier);
		
		
		

        var keys = new List<string>(nodeTraffic.Keys);

        foreach (var ip in keys)
        {
            // decay
            nodeTraffic[ip] = Mathf.Max(0f, nodeTraffic[ip] - trafficDecayPerSecond * Time.deltaTime);

            // map traffic -> target scale (soft curve)
            float t = Mathf.Log(1f + nodeTraffic[ip]); // 0.. slowly grows
            float targetScale = Mathf.Clamp(baseScale + (t * baseScale * 0.35f), baseScale, maxScale);

            nodeGenerator.LerpNodeScale(ip, targetScale, scaleLerpSpeed);
			
			nodeGenerator.SetNodeIntensity(ip, 1f + t);

            // cleanup
            if (nodeTraffic[ip] <= 0.001f)
                nodeTraffic.Remove(ip);
        }
    }

    void ApplyProtocolColor(GameObject p, string protoRaw)
    {
        var renderer = p.GetComponent<Renderer>();
        if (renderer == null) return;

        string proto = (protoRaw ?? "").ToUpperInvariant();
        Color c;

        if (proto.Contains("TCP")) c = Color.blue;
        else if (proto.Contains("UDP")) c = Color.green;
        else if (proto.Contains("DNS")) c = Color.yellow;
        else c = Color.red;

        var mat = renderer.material;

        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", c);
        else if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", c);

        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", c * 2.5f);
        }
    }

    System.Collections.IEnumerator MovePacket(GameObject p, Vector3 start, Vector3 end)
    {
        float t = 0f;
        start.z = zOffset;
        end.z = zOffset;

        while (t < 1f && p != null)
        {
            t += Time.deltaTime / Mathf.Max(0.0001f, packetTravelTime);
            p.transform.position = Vector3.Lerp(start, end, t);
            yield return null;
        }

        if (p != null)
        {
            if (packetPool != null) packetPool.Release(p);
            else Destroy(p);
        }
    }

    void ReceiveLoop()
    {
        IPEndPoint ep = new IPEndPoint(IPAddress.Any, listenPort);

        try
        {
            while (running)
            {
                byte[] data = udpClient.Receive(ref ep);
                string json = Encoding.UTF8.GetString(data);

                LivePacket pkt = JsonUtility.FromJson<LivePacket>(json);
                if (pkt == null) continue;

                lock (queueLock)
                {
                    queue.Enqueue(pkt);
                    while (queue.Count > maxQueueSize)
                        queue.Dequeue();
                }
            }
        }
        catch (Exception)
        {
            // socket closed on quit
        }
    }

    void OnApplicationQuit()
    {
        running = false;

        try { udpClient?.Close(); } catch { }
        try
        {
            if (recvThread != null && recvThread.IsAlive)
                recvThread.Join(200);
        }
        catch { }
    }

    bool IsLocalIp(string ip)
    {
        if (string.IsNullOrEmpty(ip)) return false;

        return ip.StartsWith("192.168.") ||
               ip.StartsWith("10.") ||
               ip.StartsWith("172.16.") || ip.StartsWith("172.17.") ||
               ip.StartsWith("172.18.") || ip.StartsWith("172.19.") ||
               ip.StartsWith("172.2") || ip.StartsWith("172.3");
    }

    string NormalizeIpSmart(string ip)
    {
        if (string.IsNullOrEmpty(ip)) return ip;
        if (IsLocalIp(ip)) return ip;

        if (!publicIpCounts.ContainsKey(ip))
            publicIpCounts[ip] = 0;

        publicIpCounts[ip]++;

        if (publicIpCounts.Count <= maxPublicNodes)
            return ip;

        return publicIpCounts.ContainsKey(ip) ? ip : "INTERNET";
    }
}
