using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PackagingUnitSlot
{
    public string unitName = "Packaging Unit";
    public PackagingMachine packagingMachine;
    public ConveyorBeltMachine conveyorBelt;
    [Tooltip("Bu ünite satın alındığında açılacak ek oda/dekor objeleri")]
    public GameObject[] extraObjectsToEnable;
}

public class PackagingManager : MonoBehaviour
{
    public static PackagingManager Instance { get; private set; }

    public static event Action OnPackagingPurchased;

    [Header("Satın Alma Ayarları")]
    [SerializeField] private int baseCost = 6500;
    [SerializeField] private float costMultiplier = 2.2f;
    [SerializeField] private int initialUnlockedCount = 0;
    [SerializeField] private string saveKey = "PackagingUnits_UnlockedCount";

    [Header("Paketleme + Bant Ünite Listesi")]
    [SerializeField] private List<PackagingUnitSlot> packagingUnits = new List<PackagingUnitSlot>();

    private int _purchasedCount = 0;

    public int PurchasedCount => _purchasedCount;
    public int MaxUnitCount => packagingUnits != null ? packagingUnits.Count : 0;
    public bool IsUnlocked => _purchasedCount > 0;
    public bool IsMaxed => _purchasedCount >= MaxUnitCount;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        _purchasedCount = PlayerPrefs.GetInt(saveKey, initialUnlockedCount);
        _purchasedCount = Mathf.Clamp(_purchasedCount, 0, MaxUnitCount);
    }

    private void Start()
    {
        SyncAllUnits();
    }

    public int GetCost()
    {
        if (IsMaxed) return 0;
        return Mathf.RoundToInt(baseCost * Mathf.Pow(costMultiplier, _purchasedCount));
    }

    public bool CanBuy()
    {
        return !IsMaxed && GameManager.Instance != null && GameManager.Instance.CurrentCash >= GetCost();
    }

    public bool TryBuyPackagingRoom()
    {
        if (!CanBuy()) return false;

        int cost = GetCost();
        GameManager.Instance.SpendCash(cost);
        _purchasedCount++;
        PlayerPrefs.SetInt(saveKey, _purchasedCount);
        PlayerPrefs.Save();

        SyncAllUnits();
        OnPackagingPurchased?.Invoke();
        return true;
    }

    private void SyncAllUnits()
    {
        if (packagingUnits == null) return;

        for (int i = 0; i < packagingUnits.Count; i++)
        {
            bool unlocked = i < _purchasedCount;
            PackagingUnitSlot unit = packagingUnits[i];
            if (unit == null) continue;

            if (unit.packagingMachine != null)
                unit.packagingMachine.SetRoomUnlocked(unlocked);

            if (unit.conveyorBelt != null)
            {
                unit.conveyorBelt.gameObject.SetActive(unlocked);
                unit.conveyorBelt.SetUnlocked(unlocked);
            }

            if (unit.extraObjectsToEnable != null)
            {
                for (int j = 0; j < unit.extraObjectsToEnable.Length; j++)
                {
                    if (unit.extraObjectsToEnable[j] != null)
                        unit.extraObjectsToEnable[j].SetActive(unlocked);
                }
            }
        }
    }

    [ContextMenu("Test: Kilidi Sıfırla")]
    public void ResetLockDebug()
    {
        _purchasedCount = 0;
        PlayerPrefs.DeleteKey(saveKey);
        PlayerPrefs.Save();
        SyncAllUnits();
        OnPackagingPurchased?.Invoke();
    }
}