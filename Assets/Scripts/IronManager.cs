using System;
using System.Collections.Generic;
using UnityEngine;

public class IronManager : MonoBehaviour
{
    public static IronManager Instance { get; private set; }

    public static event Action OnIronPurchased;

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

    public int PurchasedCount => _purchasedCount;
    public int MaxIronLimit => maxIronLimit;
    public bool CanBuyNext => _purchasedCount < maxIronLimit;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (ironingZone == null) ironingZone = FindFirstObjectByType<IroningZone>();
    }

    private void Start()
    {
        _purchasedCount = Mathf.Clamp(PlayerPrefs.GetInt(SAVE_KEY, 1), 1, maxIronLimit);
        SyncActiveIrons();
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
            _purchasedCount++;
            PlayerPrefs.SetInt(SAVE_KEY, _purchasedCount);
            PlayerPrefs.Save();

            SyncActiveIrons();
            OnIronPurchased?.Invoke();
            return true;
        }

        return false;
    }

    private void SyncActiveIrons()
    {
        // 1. Sahnedeki önceden yerleştirilmiş ütüleri aç/kapa
        for (int i = 0; i < prePlacedIrons.Count; i++)
        {
            if (prePlacedIrons[i] != null)
            {
                prePlacedIrons[i].gameObject.SetActive(i < _purchasedCount);
            }
        }

        // 2. Eğer prefab ile dinamik üretiliyorsa eksikleri tamamla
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
                currentActive++;
            }
        }
    }
}