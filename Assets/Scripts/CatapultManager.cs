using System.Collections.Generic;
using UnityEngine;

public class CatapultManager : MonoBehaviour
{
    public static CatapultManager Instance { get; private set; }

    [Header("Sahnedeki Mancınıklar")]
    [SerializeField] private List<LaundryCatapult> allCatapults = new();

    private readonly Queue<LaundryItemData> _pendingQueue = new();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (allCatapults.Count == 0)
        {
            allCatapults.AddRange(GetComponentsInChildren<LaundryCatapult>(true));
            Debug.Log($"<color=orange>[CATAPULT MGR]</color> Child objelerden {allCatapults.Count} mancınık bulundu.");
        }
    }

    private void Update()
    {
        // Kuyrukta bekleyen çamaşır varsa ve müsait mancınık açıldıysa hemen fırlat
        if (_pendingQueue.Count > 0)
        {
            LaundryCatapult availableCatapult = GetAvailableCatapult();
            if (availableCatapult != null)
            {
                LaundryItemData item = _pendingQueue.Dequeue();
                Debug.Log($"<color=orange>[CATAPULT MGR]</color> Kuyruktan {item.assetName} alındı, mancınığa ateşletiliyor!");
                availableCatapult.TryLaunch(item);
            }
        }
    }

    public void EnqueueLaundryForLaunch(LaundryItemData item)
    {
        if (item == null) return;

        LaundryCatapult availableCatapult = GetAvailableCatapult();

        if (availableCatapult != null)
        {
            Debug.Log($"<color=orange>[CATAPULT MGR]</color> Boş mancınık bulundu! {item.assetName} doğrudan ateşleniyor.");
            availableCatapult.TryLaunch(item);
        }
        else
        {
            Debug.LogWarning($"<color=orange>[CATAPULT MGR]</color> Tüm mancınıklar meşgul! {item.assetName} kuyruğa eklendi. (Kuyruk Boyutu: {_pendingQueue.Count + 1})");
            _pendingQueue.Enqueue(item);
        }
    }

    public LaundryCatapult GetAvailableCatapult()
    {
        for (int i = 0; i < allCatapults.Count; i++)
        {
            if (allCatapults[i] != null && allCatapults[i].IsUnlocked && !allCatapults[i].IsBusy)
            {
                return allCatapults[i];
            }
        }
        return null;
    }

    public void UnlockCatapultByIndex(int index)
    {
        if (index >= 0 && index < allCatapults.Count)
        {
            allCatapults[index].SetUnlocked(true);
            Debug.Log($"<color=orange>[CATAPULT MGR]</color> {index}. Mancınık açıldı!");
        }
    }
}