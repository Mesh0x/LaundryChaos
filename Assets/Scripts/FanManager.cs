using System;
using System.Collections.Generic;
using UnityEngine;

public class FanManager : MonoBehaviour
{
    public static FanManager Instance { get; private set; }

    [Header("Oda Kilidi Bağlantısı")]
    [SerializeField] private RoomUnlockZone dryerRoomUnlock;

    [Header("Fan (Vantilatör) Üretim Ayarları")]
    [Tooltip("Satın alındıkça sahnede oluşacak Fan Prefab'ı")]
    [SerializeField] private GameObject fanPrefab;
    [Tooltip("Fanların sırayla oluşacağı boş Transform noktaları (Slotlar)")]
    [SerializeField] private List<Transform> fanSpawnPoints = new List<Transform>();

    [Header("Ortak Kurutma Alanı Ayarları")]
    [Tooltip("Tüm fanların ortak tarayacağı kurutma alanı boyutu")]
    [SerializeField] private Vector2 sharedDryingAreaSize = new Vector2(6f, 6f);
    [Tooltip("Kurutma alanının merkez noktası")]
    [SerializeField] private Transform sharedAreaCenter;

    [Header("Ekonomi (Satın Alma)")]
    [SerializeField] private int baseFanCost = 3000;
    [SerializeField] private float costMultiplier = 1.8f;

    private readonly List<Fan> _activeFans = new List<Fan>();
    private const string SAVE_KEY = "Bought_Fans";

    public int PurchasedFanCount => PlayerPrefs.GetInt(SAVE_KEY, 1); 
    public int MaxFanCount => fanSpawnPoints.Count; 

    public bool IsDryerRoomUnlocked => dryerRoomUnlock != null && dryerRoomUnlock.IsUnlocked;

    public Vector2 SharedDryingAreaSize => sharedDryingAreaSize;
    public Transform SharedAreaCenter => sharedAreaCenter != null ? sharedAreaCenter : transform;

    public static event Action OnFanPurchased;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    private void Start()
    {
        SpawnPurchasedFans();
    }

    public int GetNextCost()
    {
        return Mathf.RoundToInt(baseFanCost * Mathf.Pow(costMultiplier, PurchasedFanCount - 1));
    }

    public bool CanBuyNext()
    {
        return IsDryerRoomUnlocked && PurchasedFanCount < MaxFanCount;
    }

    public bool TryBuyNextFan()
    {
        if (!CanBuyNext()) return false;
        
        int cost = GetNextCost();
        if (GameManager.Instance != null && GameManager.Instance.SpendCash(cost))
        {
            int nextCount = PurchasedFanCount + 1;
            PlayerPrefs.SetInt(SAVE_KEY, nextCount);
            PlayerPrefs.Save();
            
            SpawnSingleFan(nextCount - 1, isNewPurchase: true); 
            OnFanPurchased?.Invoke();
            return true;
        }
        return false;
    }

    private void SpawnPurchasedFans()
    {
        int count = Mathf.Clamp(PurchasedFanCount, 1, MaxFanCount);
        for (int i = 0; i < count; i++)
        {
            SpawnSingleFan(i, isNewPurchase: false);
        }
    }

    private void SpawnSingleFan(int index, bool isNewPurchase)
    {
        if (index < 0 || index >= fanSpawnPoints.Count || fanPrefab == null) return;

        Transform spawnPoint = fanSpawnPoints[index];
        if (spawnPoint == null) return;

        Fan existingFan = spawnPoint.GetComponentInChildren<Fan>(true);
        if (existingFan != null)
        {
            existingFan.SetUnlocked(true);
            if (!_activeFans.Contains(existingFan)) _activeFans.Add(existingFan);

            if (existingFan.TryGetComponent<MachineBuildSequence>(out var existingSeq))
            {
                if (isNewPurchase) existingSeq.PlayBuildAnimation();
                else existingSeq.ShowInstant();
            }
            else if (isNewPurchase)
            {
                ParachuteDropHelper.DropFromSky(existingFan.gameObject, spawnPoint.position);
            }
            return;
        }

        GameObject newFanObj = Instantiate(fanPrefab, spawnPoint.position, spawnPoint.rotation, spawnPoint);
        if (newFanObj.TryGetComponent<Fan>(out var fanScript))
        {
            fanScript.SetUnlocked(true);
            _activeFans.Add(fanScript);

            if (newFanObj.TryGetComponent<MachineBuildSequence>(out var newSeq))
            {
                if (isNewPurchase) newSeq.PlayBuildAnimation();
                else newSeq.ShowInstant();
            }
            else if (isNewPurchase)
            {
                ParachuteDropHelper.DropFromSky(newFanObj, spawnPoint.position);
            }
        }
    }

    private void OnDrawGizmos()
    {
        Vector3 center = sharedAreaCenter != null ? sharedAreaCenter.position : transform.position;
        Gizmos.color = new Color(0f, 1f, 1f, 0.12f);
        Gizmos.DrawCube(center, new Vector3(sharedDryingAreaSize.x, sharedDryingAreaSize.y, 0f));
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(center, new Vector3(sharedDryingAreaSize.x, sharedDryingAreaSize.y, 0f));
    }
}