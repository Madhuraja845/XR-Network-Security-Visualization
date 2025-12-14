using TMPro;
using UnityEngine;

public class WorldSpaceNodeInfoUI : MonoBehaviour
{
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI bodyText;

    void Awake()
    {
        gameObject.SetActive(false);
    }

    public void Show(string ip, Vector3 worldPos)
    {
        titleText.text = ip;
        bodyText.text = "Live traffic node";

        transform.position = worldPos + Vector3.up * 0.6f;
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}

