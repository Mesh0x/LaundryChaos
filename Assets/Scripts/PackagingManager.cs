using System;
using UnityEngine;

public class PackagingManager : MonoBehaviour
{
    public static PackagingManager Instance { get; private set; }

    public static event Action OnPackagingPurchased;

    [Header("Satın Alma Ayarları")]
    [SerializeField] private int baseCost = 6500;
    [SerializeField] private bool isUnlockedByDefault = false;
    [SerializeField] private string saveKey = "PackagingRoom_Unlocked";

    [Header("Makine Referansı")]
    [SerializeField] private PackagingMachine packagingMachine;

    private bool _isUnlocked = false;
    public bool IsUnlocked => _isUnlocked;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (packagingMachine == null)
            packagingMachine = FindFirstObjectByType<PackagingMachine>();

        _isUnlocked = PlayerPrefs.GetInt(saveKey, isUnlockedByDefault ? 1 : 0) == 1;
    }

    private void Start()
    {
        SyncMachineState();
    }

    public int GetCost() => baseCost;

    public bool CanBuy()
    {
        return !_isUnlocked && GameManager.Instance != null && GameManager.Instance.CurrentCash >= baseCost;
    }

    public bool TryBuyPackagingRoom()
    {
        if (!CanBuy()) return false;

        GameManager.Instance.SpendCash(baseCost);
        _isUnlocked = true;
        PlayerPrefs.SetInt(saveKey, 1);
        PlayerPrefs.Save();

        SyncMachineState();
        OnPackagingPurchased?.Invoke();
        return true;
    }

    private void SyncMachineState()
    {
        if (packagingMachine != null)
        {
            packagingMachine.SetRoomUnlocked(_isUnlocked);
        }
    }

    [ContextMenu("Test: Kilidi Sıfırla")]
    public void ResetLockDebug()
    {
        _isUnlocked = false;
        PlayerPrefs.DeleteKey(saveKey);
        PlayerPrefs.Save();
        SyncMachineState();
        OnPackagingPurchased?.Invoke();
    }
}