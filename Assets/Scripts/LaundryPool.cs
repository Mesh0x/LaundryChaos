using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LaundryPool : MonoBehaviour
{
    public static LaundryPool Instance { get; private set; }

    [Header("Ön Yükleme (Prewarm) Ayarları")]
    [Tooltip("Oyun açılır açılmaz sahne donmasın diye havuza önceden üretilecek temel prefab'lar")]
    [SerializeField] private List<PrewarmItem> prewarmList = new List<PrewarmItem>();

    [Tooltip("Her karede en fazla kaç obje üretilsin. 0 = hepsini Awake'te tek seferde üret (eski davranış).")]
    [SerializeField] private int prewarmPerFrame = 8;

    [System.Serializable]
    public struct PrewarmItem
    {
        public GameObject prefab;
        public int count;
    }

    private const string CLONE_SUFFIX = "(Clone)";

    private readonly Dictionary<string, Queue<GameObject>> pool = new Dictionary<string, Queue<GameObject>>();
    private readonly HashSet<int> _owned = new HashSet<int>(); // havuzun yönettiği objeler

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;

            if (prewarmPerFrame <= 0) PrewarmAll();
            else StartCoroutine(PrewarmRoutine());
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private Queue<GameObject> GetQueue(string key)
    {
        if (!pool.TryGetValue(key, out Queue<GameObject> q))
        {
            q = new Queue<GameObject>();
            pool[key] = q;
        }
        return q;
    }

    private void CreatePrewarmObject(GameObject prefab, string key, Queue<GameObject> q)
    {
        GameObject obj = Instantiate(prefab, Vector3.zero, Quaternion.identity, transform);
        obj.name = key;
        obj.SetActive(false);
        _owned.Add(obj.GetInstanceID());
        q.Enqueue(obj);
    }

    private void PrewarmAll()
    {
        if (prewarmList == null) return;

        for (int i = 0; i < prewarmList.Count; i++)
        {
            PrewarmItem item = prewarmList[i];
            if (item.prefab == null || item.count <= 0) continue;

            string key = item.prefab.name;
            Queue<GameObject> q = GetQueue(key);
            for (int c = 0; c < item.count; c++) CreatePrewarmObject(item.prefab, key, q);
        }
    }

    // Açılış hitch'ini önlemek için üretimi birkaç frame'e yayar
    private IEnumerator PrewarmRoutine()
    {
        if (prewarmList == null) yield break;

        int madeThisFrame = 0;

        for (int i = 0; i < prewarmList.Count; i++)
        {
            PrewarmItem item = prewarmList[i];
            if (item.prefab == null || item.count <= 0) continue;

            string key = item.prefab.name;
            Queue<GameObject> q = GetQueue(key);

            for (int c = 0; c < item.count; c++)
            {
                CreatePrewarmObject(item.prefab, key, q);
                madeThisFrame++;

                if (madeThisFrame >= prewarmPerFrame)
                {
                    madeThisFrame = 0;
                    yield return null;
                }
            }
        }
    }

    public GameObject Spawn(GameObject prefab, Vector3 position)
    {
        if (prefab == null) return null;

        string key = prefab.name;
        Queue<GameObject> q = GetQueue(key);

        while (q.Count > 0)
        {
            GameObject obj = q.Dequeue();
            if (obj == null) continue; // sahne değişiminde yok olmuş olabilir

            obj.transform.SetPositionAndRotation(position, Quaternion.identity);
            obj.SetActive(true);
            return obj;
        }

        // Havuzda kalmadıysa mecburen yeni üret
        GameObject newObj = Instantiate(prefab, position, Quaternion.identity);
        newObj.name = key; // "(Clone)" eki olmasın ki Despawn doğru key'e girsin
        _owned.Add(newObj.GetInstanceID());
        return newObj;
    }

    // Bu obje havuz tarafından yönetiliyor mu? (Destroy yerine Despawn edilmeli mi)
    public bool IsPooled(GameObject obj)
    {
        return obj != null && _owned.Contains(obj.GetInstanceID());
    }

    public void Despawn(GameObject obj)
    {
        if (obj == null) return;

        // Zaten havuzda (inaktif) ise ikinci kez kuyruğa girmesin
        if (!obj.activeSelf) return;

        _owned.Add(obj.GetInstanceID());

        string key = obj.name;
        if (key.EndsWith(CLONE_SUFFIX, System.StringComparison.Ordinal))
        {
            key = key.Substring(0, key.Length - CLONE_SUFFIX.Length);
        }

        obj.SetActive(false);
        obj.transform.SetParent(transform);
        GetQueue(key).Enqueue(obj);
    }
}