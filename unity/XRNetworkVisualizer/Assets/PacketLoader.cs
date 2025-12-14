using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Packet
{
    public string src;
    public string dst;
    public string proto;
    public string time;
}

public class PacketLoader : MonoBehaviour
{
    public List<Packet> packets = new List<Packet>();

    void Start()
    {
        // packets.json must be inside Assets/Resources/packets.json
        TextAsset jsonFile = Resources.Load<TextAsset>("packets");

        if (jsonFile == null)
        {
            Debug.LogError("Could not find packets.json in Resources!");
            return;
        }

        Packet[] packetArray = JsonHelper.FromJson<Packet>(jsonFile.text);
        packets = new List<Packet>(packetArray);

        Debug.Log("Loaded packets: " + packets.Count);
    }
}
