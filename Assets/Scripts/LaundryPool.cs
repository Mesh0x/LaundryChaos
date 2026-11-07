using System.Collections.Generic;
using UnityEngine;

public class LaundryPool : MonoBehaviour
{
    public static LaundryPool Instance { get; private set; }

    // Prefab ismine göre (string) çamaşır kuyrukları saklar
    private Dictionary<string, Queue<GameObject>> pool = new Dictionary<string, Queue<GameObject>>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    // Instantiate YERİNE bunu kullanacağız
    public GameObject Spawn(GameObject prefab, Vector3 position)
    {
        string key = prefab.name;

        if (!pool.ContainsKey(key))
            pool[key] = new Queue<GameObject>();

        if (pool[key].Count > 0)
        {
            GameObject obj = pool[key].Dequeue();
            obj.transform.position = position;
            obj.SetActive(true);
            return obj;
        }
        else
        {
            // Havuzda kalmadıysa mecburen 1 tane yeni üret
            GameObject obj = Instantiate(prefab, position, Quaternion.identity);
            obj.name = prefab.name; // İsmindeki "(Clone)" yazısını siler, havuz uyumunu korur
            return obj;
        }
    }

    // Destroy YERİNE bunu kullanacağız
    public void Despawn(GameObject obj)
    {
        string key = obj.name;
        
        if (!pool.ContainsKey(key))
            pool[key] = new Queue<GameObject>();

        obj.SetActive(false); // Objeyi gizle ve uyut
        pool[key].Enqueue(obj); // Havuza geri koy
    }
}