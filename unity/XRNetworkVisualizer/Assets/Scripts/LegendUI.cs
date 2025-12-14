using UnityEngine;

public class LegendUI : MonoBehaviour
{
    void OnGUI()
    {
        GUI.Label(new Rect(20, 20, 300, 25),  "Legend:");
        GUI.Label(new Rect(20, 45, 300, 25),  "TCP  = Blue");
        GUI.Label(new Rect(20, 70, 300, 25),  "UDP  = Green");
        GUI.Label(new Rect(20, 95, 300, 25),  "DNS  = Yellow");
        GUI.Label(new Rect(20, 120, 300, 25), "Other = Red");
    }
}
