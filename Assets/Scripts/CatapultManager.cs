using System;
using System.Collections.Generic;
using UnityEngine;

public class CatapultManager : MonoBehaviour
{
    public static CatapultManager Instance { get; private set; }
    private static readonly Dictionary<string, CatapultManager> ChannelRegistry = new();

    public static event Action OnCatapultPurchased;

    [Header("Oda / Grup Kanalı")]
    [Tooltip("Örn: DryerRoom, IronRoom, Room3")]
    [SerializeField] private string channelID = "DryerRoom";

    [Header("Odaya Özel Ortak Hedef Düşme Alanı")]
    [Tooltip("Bu odadaki tüm mancınıkların fırlatacağı ortak hedef alanı merkezi")]
    [SerializeField] private Vector2 targetAreaCenter;
    [Tooltip("Hedef alanının genişlik ve yüksekliği")]
    [SerializeField] private Vector2 targetAreaSize = new Vector2(3f, 2f);

    [Header("Varsayılan / Ücretsiz Kurulum Modu")]
    [Tooltip("İşaretlenirse bu oda için satın alma yapılmaz; mancınıklar baştan hazır kurulur.")]
    [SerializeField] private bool isFreeDefaultRoom = false;
    [SerializeField] private int defaultSpawnCount = 1;

    [Header("Prefab & Spawn Noktaları")]
    [SerializeField] private GameObject catapultPrefab;
    [Tooltip("Mancınıkların dizileceği slot transformları")]
    [SerializeField] private List<Transform> spawnSlots = new();

    [Header("Ekonomi & Kilit (Normal Odalar İçin)")]
    [SerializeField] private RoomUnlockZone assignedRoomUnlock;
    [SerializeField] private int baseCatapultCost = 2500;
    [SerializeField] private float costMultiplier = 1.6f;

    private readonly List<LaundryCatapult> _activeCatapults = new();
    private int _purchasedCount = 0;
    private string SaveKey => $"Catapult_Count_{channelID}";

    public string ChannelID => channelID;
    public int PurchasedCatapultCount => _purchasedCount;
    public int MaxCatapultCount => spawnSlots.Count > 0 ? spawnSlots.Count : 5;
    public bool IsRoomUnlocked => assignedRoomUnlock == null || assignedRoomUnlock.IsUnlocked;
    public bool IsFreeDefaultRoom => isFreeDefaultRoom;

    private void Awake()
    {
        if (Instance == null && (channelID == "DryerRoom" || string.IsNullOrEmpty(channelID)))
        {
            Instance = this;
        }

        if (!string.IsNullOrEmpty(channelID))
        {
            ChannelRegistry[channelID] = this;
        }

        if (targetAreaCenter == Vector2.zero)
        {
            targetAreaCenter = (Vector2)transform.position + Vector2.right * 3f;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (!string.IsNullOrEmpty(channelID) && ChannelRegistry.ContainsKey(channelID) && ChannelRegistry[channelID] == this)
        {
            ChannelRegistry.Remove(channelID);
        }
    }

    private void Start()
    {
        if (isFreeDefaultRoom)
        {
            _purchasedCount = Mathf.Clamp(defaultSpawnCount, 1, MaxCatapultCount);
        }
        else
        {
            _purchasedCount = Mathf.Clamp(PlayerPrefs.GetInt(SaveKey, 1), 1, MaxCatapultCount);
        }

        SpawnAndSyncCatapults(playAnimForNew: false);
    }

    public static CatapultManager GetByChannel(string channel)
    {
        if (string.IsNullOrEmpty(channel)) return Instance;
        ChannelRegistry.TryGetValue(channel, out var manager);
        return manager != null ? manager : Instance;
    }

    public Vector3 GetRandomTargetPosition()
    {
        float halfW = targetAreaSize.x * 0.5f;
        float halfH = targetAreaSize.y * 0.5f;
        return new Vector3(
            targetAreaCenter.x + UnityEngine.Random.Range(-halfW, halfW),
            targetAreaCenter.y + UnityEngine.Random.Range(-halfH, halfH),
            0f
        );
    }

    public int GetNextCost()
    {
        if (isFreeDefaultRoom || _purchasedCount >= MaxCatapultCount) return 0;
        return Mathf.RoundToInt(baseCatapultCost * Mathf.Pow(costMultiplier, _purchasedCount - 1));
    }

    public bool CanBuyNext()
    {
        if (isFreeDefaultRoom) return false;
        return IsRoomUnlocked && _purchasedCount < MaxCatapultCount;
    }

    public bool TryBuyNextCatapult()
    {
        if (!CanBuyNext() || GameManager.Instance == null) return false;

        int cost = GetNextCost();
        if (GameManager.Instance.SpendCash(cost))
        {
            _purchasedCount++;
            PlayerPrefs.SetInt(SaveKey, _purchasedCount);
            PlayerPrefs.Save();

            SpawnAndSyncCatapults(playAnimForNew: true);
            OnCatapultPurchased?.Invoke();
            return true;
        }

        return false;
    }

    private void SpawnAndSyncCatapults(bool playAnimForNew)
    {
        if (catapultPrefab == null)
        {
            Debug.LogError($"<color=red>[CatapultManager - {channelID}]</color> Catapult Prefab atanmamış!");
            return;
        }

        while (_activeCatapults.Count < _purchasedCount)
        {
            int nextIndex = _activeCatapults.Count;
            Vector3 spawnPos = transform.position;
            Quaternion spawnRot = Quaternion.identity;

            if (nextIndex < spawnSlots.Count && spawnSlots[nextIndex] != null)
            {
                spawnPos = spawnSlots[nextIndex].position;
                spawnRot = spawnSlots[nextIndex].rotation;
            }

            GameObject obj = Instantiate(catapultPrefab, spawnPos, spawnRot, transform);
            obj.name = $"Catapult_{channelID}_{nextIndex + 1}";

            if (obj.TryGetComponent<LaundryCatapult>(out var catapult))
            {
                catapult.InitializeFromManager(this);
                catapult.SetUnlocked(true);
                _activeCatapults.Add(catapult);
            }

            if (obj.TryGetComponent<MachineBuildSequence>(out var buildSeq))
            {
                if (playAnimForNew) buildSeq.PlayBuildAnimation();
                else buildSeq.ShowInstant();
            }
        }
    }

    public bool EnqueueLaundryForLaunch(LaundryItemData item)
    {
        if (item == null || _activeCatapults.Count == 0) return false;

        for (int i = 0; i < _activeCatapults.Count; i++)
        {
            var cat = _activeCatapults[i];
            if (cat != null && cat.IsUnlocked && !cat.IsBusy)
            {
                cat.TryLaunch(item);
                return true;
            }
        }

        if (_activeCatapults[0] != null && _activeCatapults[0].IsUnlocked)
        {
            _activeCatapults[0].TryLaunch(item);
            return true;
        }

        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.85f);
        Gizmos.DrawWireCube(targetAreaCenter, new Vector3(targetAreaSize.x, targetAreaSize.y, 0.1f));

        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.15f);
        Gizmos.DrawCube(targetAreaCenter, new Vector3(targetAreaSize.x, targetAreaSize.y, 0.1f));

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position, targetAreaCenter);
    }
}