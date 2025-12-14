using System.Collections.Generic;
using UnityEngine;

public class PacketPool : MonoBehaviour
{
    public GameObject packetPrefab;
    public int initialSize = 200;

    private readonly Queue<GameObject> pool = new Queue<GameObject>();

    void Start()
    {
        for (int i = 0; i < initialSize; i++)
        {
            var obj = Instantiate(packetPrefab, Vector3.zero, Quaternion.identity, this.transform);
            obj.SetActive(false);
            pool.Enqueue(obj);
        }
    }

    public GameObject Get(Vector3 position)
    {
        GameObject obj = pool.Count > 0 ? pool.Dequeue() : Instantiate(packetPrefab, Vector3.zero, Quaternion.identity, this.transform);
        obj.transform.position = position;
        obj.SetActive(true);
        return obj;
    }

    public void Release(GameObject obj)
    {
        obj.SetActive(false);
        pool.Enqueue(obj);
    }
}
