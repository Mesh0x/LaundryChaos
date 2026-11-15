using System;
using System.Collections.Generic;
using UnityEngine;

public class IronManager : MonoBehaviour
{
    public static IronManager Instance { get; private set; }

    public static event Action OnIronPurchased;

    [Header("Oda Kilidi Referansı")]
    [SerializeField] private RoomUnlockZone ironRoomUnlock;

    [Header("Satın Alma Ayarları")]
    [SerializeField] private int baseIronCost = 1200;
    [SerializeField] private float costMultiplier = 1.65f;
    [SerializeField] private int maxIronLimit = 5;

    [Header("Prefab & Masa Referansı")]
    [SerializeField] private GameObject ironPrefab;
    [SerializeField] private IroningZone ironingZone;

    [Header("Sahnedeki Hazır Ütüler (Varsa)")]
    [SerializeField] private List<IronTool> prePlacedIrons = new();

    private int _purchasedCount = 1;
    private const string SAVE_KEY = "Iron_Purchased_Count";

    public bool IsRoomUnlocked => ironRoomUnlock == null || ironRoomUnlock.IsUnlocked;
    public int PurchasedCount => _purchasedCount;
    public int MaxIronLimit => maxIronLimit;
    public bool CanBuyNext => IsRoomUnlocked && _purchasedCount < maxIronLimit;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (ironingZone == null) ironingZone = FindFirstObjectByType<IroningZone>();
    }

    private void Start()
    {
        _purchasedCount = Mathf.Clamp(PlayerPrefs.GetInt(SAVE_KEY, 1), 1, maxIronLimit);
        SyncActiveIrons(newlyUnlockedIndex: -1);
    }

    public int GetNextCost()
    {
        if (_purchasedCount >= maxIronLimit) return 0;
        return Mathf.RoundToInt(baseIronCost * Mathf.Pow(costMultiplier, _purchasedCount - 1));
    }

    public bool TryBuyNextIron()
    {
        if (!CanBuyNext || GameManager.Instance == null) return false;

        int cost = GetNextCost();
        if (GameManager.Instance.SpendCash(cost))
        {
            int newIndex = _purchasedCount;
            _purchasedCount++;
            PlayerPrefs.SetInt(SAVE_KEY, _purchasedCount);
            PlayerPrefs.Save();

            SyncActiveIrons(newlyUnlockedIndex: newIndex);
            OnIronPurchased?.Invoke();
            return true;
        }

        return false;
    }

    private void SyncActiveIrons(int newlyUnlockedIndex)
    {
        for (int i = 0; i < prePlacedIrons.Count; i++)
        {
            if (prePlacedIrons[i] != null)
            {
                bool active = i < _purchasedCount;
                prePlacedIrons[i].gameObject.SetActive(active);

                if (active && prePlacedIrons[i].TryGetComponent<MachineBuildSequence>(out var buildSeq))
                {
                    if (i == newlyUnlockedIndex) buildSeq.PlayBuildAnimation();
                    else buildSeq.ShowInstant();
                }
            }
        }

        if (ironPrefab != null && ironingZone != null)
        {
            int currentActive = prePlacedIrons.Count;
            while (currentActive < _purchasedCount)
            {
                GameObject newIron = Instantiate(ironPrefab, transform);
                if (newIron.TryGetComponent<IronTool>(out var tool))
                {
                    prePlacedIrons.Add(tool);
                }

                if (newIron.TryGetComponent<MachineBuildSequence>(out var buildSeq))
                {
                    if (currentActive == newlyUnlockedIndex) buildSeq.PlayBuildAnimation();
                    else buildSeq.ShowInstant();
                }

                currentActive++;
            }
        }
    }
}