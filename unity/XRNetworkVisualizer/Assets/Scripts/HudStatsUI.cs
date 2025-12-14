using UnityEngine;
using TMPro;

public class HudStatsUI : MonoBehaviour
{
    [Header("References")]
    public UdpPacketReceiver receiver;
    public NodeGenerator nodeGenerator;

    [Header("UI Text")]
    public TextMeshProUGUI statsText;

    private int lastTotalPackets = 0;
    private float timer = 0f;

    void Start()
    {
        if (statsText == null)
        {
            Debug.LogError("HudStatsUI: StatsText is not assigned!");
            enabled = false;
            return;
        }

        Debug.Log("HudStatsUI running");
    }

    void Update()
    {
        if (receiver == null || nodeGenerator == null) return;

        timer += Time.deltaTime;

        // Update HUD once per second
        if (timer < 1f) return;

        int totalPackets = receiver.TotalPacketsRendered;
        int delta = totalPackets - lastTotalPackets;
        float packetsPerSecond = delta / timer;

        lastTotalPackets = totalPackets;
        timer = 0f;

        statsText.text =
            $"Packets/sec: {packetsPerSecond:F1}\n" +
            $"Total packets: {totalPackets}\n" +
            $"Queue size: {receiver.CurrentQueueSize}\n" +
            $"Unique nodes: {nodeGenerator.NodeCount}";
    }
}
