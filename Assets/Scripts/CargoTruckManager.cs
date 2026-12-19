using System;
using UnityEngine;

public class CargoTruckManager : MonoBehaviour
{
    public static CargoTruckManager Instance { get; private set; }

    public static event Action OnTruckPurchased;

    [Header("Satın Alma Ayarları")]
    [SerializeField] private int baseCost = 8000;
    [SerializeField] private bool isUnlockedByDefault = false;
    [SerializeField] private string saveKey = "CargoTruck_Purchased";

    [Header("Oda Kilidi Şartı")]
    [SerializeField] private RoomUnlockZone requiredRoom;

    [Header("Referanslar")]
    [SerializeField] private CargoTruck truck;

    private bool _isPurchased = false;
    public bool IsPurchased => _isPurchased;
    public bool IsRequiredRoomUnlocked => requiredRoom == null || requiredRoom.IsUnlocked;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (truck == null) truck = FindFirstObjectByType<CargoTruck>();

        _isPurchased = PlayerPrefs.GetInt(saveKey, isUnlockedByDefault ? 1 : 0) == 1;
    }

    private void Start()
    {
        if (truck != null)
        {
            truck.gameObject.SetActive(_isPurchased);
            // Aktifse CargoTruck kendi Start() metodu içinde seferi başlatacaktır.
        }
    }

    public int GetCost() => baseCost;

    public bool CanBuy()
    {
        bool roomUnlocked = IsRequiredRoomUnlocked;
        bool packagingUnlocked = PackagingManager.Instance != null && PackagingManager.Instance.IsUnlocked;
        return roomUnlocked && packagingUnlocked && !_isPurchased && GameManager.Instance != null && GameManager.Instance.CurrentCash >= baseCost;
    }

    public bool TryBuyTruck()
    {
        if (!CanBuy()) return false;

        GameManager.Instance.SpendCash(baseCost);
        _isPurchased = true;
        PlayerPrefs.SetInt(saveKey, 1);
        PlayerPrefs.Save();

        if (truck != null)
        {
            truck.gameObject.SetActive(true);
            truck.StartTrip();
        }

        OnTruckPurchased?.Invoke();
        return true;
    }

    /// <summary>
    /// Seviye 1: 18s -> Seviye 5: 4s bekleme süresi
    /// </summary>
    public float GetRespawnDelay()
    {
        int lvl = GetSkillLevel(SkillData.SkillEffectType.TruckDeliverySpeed);
        float[] delays = new float[] { 18f, 14f, 10f, 7f, 4f };
        return delays[Mathf.Clamp(lvl - 1, 0, delays.Length - 1)];
    }

    /// <summary>
    /// Seviye 1: 1.0x hız -> Seviye 5: 1.8x hız
    /// </summary>
    public float GetSpeedMultiplier()
    {
        int lvl = GetSkillLevel(SkillData.SkillEffectType.TruckDeliverySpeed);
        return 1f + ((lvl - 1) * 0.20f);
    }

    /// <summary>
    /// Seviye 1: %60 oran -> Seviye 5: %100 oran
    /// </summary>
    public float GetPayoutMultiplier()
    {
        if (SkillTreeManager.Instance != null)
        {
            float val = SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.TruckPayoutQuality);
            if (val > 0.01f) return val;
        }
        return 0.60f; // Başlangıç seviyesi
    }

    /// <summary>
    /// Kamyon geldiğinde otomatik açan kapı yeteneği var mı?
    /// </summary>
    public bool HasAutoGarageDoor()
    {
        if (SkillTreeManager.Instance != null)
        {
            return SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.AutoGarageDoor) > 0;
        }
        return false;
    }

    private int GetSkillLevel(SkillData.SkillEffectType type)
    {
        if (SkillTreeManager.Instance != null)
        {
            return Mathf.Max(1, SkillTreeManager.Instance.GetLevelByEffectType(type));
        }
        return 1;
    }

    [ContextMenu("Test: Kilidi Sıfırla")]
    public void ResetLockDebug()
    {
        _isPurchased = false;
        PlayerPrefs.DeleteKey(saveKey);
        PlayerPrefs.Save();
        if (truck != null) truck.gameObject.SetActive(false);
        OnTruckPurchased?.Invoke();
    }
}