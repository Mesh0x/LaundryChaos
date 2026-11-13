using System;
using System.Collections.Generic;
using UnityEngine;

public class TransferMachineManager : MonoBehaviour
{
    public static TransferMachineManager Instance { get; private set; }

    [Header("Oda Kilidi Bağlantısı")]
    [SerializeField] private RoomUnlockZone dryerRoomUnlock;

    [Header("Makine Prefab")]
    [SerializeField] private GameObject transferMachinePrefab;

    [Header("Sahnede Tanımlı Profil Slotları")]
    [Tooltip("Sahnede TransferMachineSlot scripti olan Transform noktaları")]
    [SerializeField] private List<TransferMachineSlot> machineSlots = new();

    [Header("Ekonomi & Satın Alma")]
    [SerializeField] private int baseMachineCost = 4000;
    [SerializeField] private float costMultiplier = 1.75f;

    [Header("Çalışan Aktif Makineler")]
    [SerializeField] private List<WallTransferMachine> activeMachines = new();

    private readonly List<WallTransferMachine> _operationalBuffer = new(8);
    private const string SAVE_KEY = "Bought_Transfer_Machines";

    public int PurchasedCount => PlayerPrefs.GetInt(SAVE_KEY, 1);
    public int MaxMachineCount => machineSlots.Count;
    public bool IsDryerRoomUnlocked => dryerRoomUnlock == null || dryerRoomUnlock.IsUnlocked;

    public static event Action OnTransferMachinePurchased;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (machineSlots.Count == 0)
        {
            machineSlots.AddRange(GetComponentsInChildren<TransferMachineSlot>(true));
        }
    }

    private void Start()
    {
        InitializeSlotsByPurchase();
    }

    private void InitializeSlotsByPurchase()
    {
        int count = Mathf.Clamp(PurchasedCount, 1, MaxMachineCount);
        Debug.Log($"<color=cyan>[TransferMachineManager]</color> Başlatılıyor... Satın Alınan: {count}, Toplam Slot: {machineSlots.Count}");

        for (int i = 0; i < count; i++)
        {
            if (i < machineSlots.Count && !machineSlots[i].IsOccupied)
            {
                machineSlots[i].SpawnMachine(transferMachinePrefab, dropWithParachute: false);

                WallTransferMachine spawned = machineSlots[i].GetComponentInChildren<WallTransferMachine>(true);
                if (spawned != null && spawned.TryGetComponent<MachineBuildSequence>(out var buildSeq))
                {
                    buildSeq.ShowInstant();
                }
            }
        }
    }

    public void RegisterMachine(WallTransferMachine machine)
    {
        if (machine != null && !activeMachines.Contains(machine))
        {
            activeMachines.Add(machine);
            Debug.Log($"<color=cyan>[TransferMachineManager]</color> Makine listeye eklendi: '{machine.name}'. Toplam Aktif: {activeMachines.Count}");
        }
    }

    public void UnregisterMachine(WallTransferMachine machine)
    {
        activeMachines.Remove(machine);
    }

    public void DistributeFromWasher(Vector3 washerPosition, List<LaundryItemData> items)
    {
        if (items == null || items.Count == 0) return;

        UpdateOperationalBuffer(targetRoomIndex: 0);

        if (_operationalBuffer.Count == 0)
        {
            Debug.LogWarning($"<color=red>[TransferManager]</color> Çamaşır dağıtılamadı! Sahnede RoomIndex 0 için çalışan operasyonel transfer makinesi bulunamadı. Toplam activeMachines: {activeMachines.Count}");
            return;
        }

        Debug.Log($"<color=green>[TransferManager]</color> Çamaşır makinesinden {items.Count} çamaşır geldi. Uygun Transfer Makinesi Sayısı: {_operationalBuffer.Count}");

        if (_operationalBuffer.Count == 1)
        {
            _operationalBuffer[0].ReceiveFromWashers(items);
            return;
        }

        for (int i = 0; i < items.Count; i++)
        {
            WallTransferMachine bestMachine = SelectOptimalMachine(washerPosition);
            bestMachine.EnqueueSingleItem(items[i]);
        }
    }

    private WallTransferMachine SelectOptimalMachine(Vector3 originPos)
    {
        WallTransferMachine best = _operationalBuffer[0];
        float bestScore = CalculateScore(best, originPos);

        for (int i = 1; i < _operationalBuffer.Count; i++)
        {
            float score = CalculateScore(_operationalBuffer[i], originPos);
            if (score < bestScore)
            {
                bestScore = score;
                best = _operationalBuffer[i];
            }
        }

        return best;
    }

    private float CalculateScore(WallTransferMachine machine, Vector3 originPos)
    {
        float dist = Vector3.Distance(machine.transform.position, originPos);
        return (machine.QueueCount * 12f) + dist;
    }

    private void UpdateOperationalBuffer(int targetRoomIndex = 0)
    {
        _operationalBuffer.Clear();
        for (int i = 0; i < activeMachines.Count; i++)
        {
            WallTransferMachine m = activeMachines[i];
            if (m != null && m.gameObject.activeInHierarchy && m.IsOperational)
            {
                int roomIdx = m.CurrentProfile != null ? m.CurrentProfile.targetRoomIndex : 0;
                if (roomIdx == targetRoomIndex)
                {
                    _operationalBuffer.Add(m);
                }
                else
                {
                    Debug.Log($"<color=grey>[TransferManager]</color> Makine '{m.name}' oda indeksi ({roomIdx}) aranan oda ({targetRoomIndex}) ile uyuşmadığı için tampona alınmadı.");
                }
            }
            else if (m != null)
            {
                Debug.LogWarning($"<color=orange>[TransferManager]</color> Makine '{m.name}' kuyruğa alınamadı: Active: {m.gameObject.activeInHierarchy}, IsOperational: {m.IsOperational}");
            }
        }
    }

    #region Ekonomi ve Satın Alma
    public int GetNextCost()
    {
        return Mathf.RoundToInt(baseMachineCost * Mathf.Pow(costMultiplier, PurchasedCount - 1));
    }

    public bool CanBuyNext()
    {
        return IsDryerRoomUnlocked && PurchasedCount < MaxMachineCount;
    }

    public bool TryBuyNextTransferMachine()
    {
        if (!CanBuyNext()) return false;

        int cost = GetNextCost();
        if (GameManager.Instance != null && GameManager.Instance.SpendCash(cost))
        {
            int nextCount = PurchasedCount + 1;
            PlayerPrefs.SetInt(SAVE_KEY, nextCount);
            PlayerPrefs.Save();

            int nextSlotIndex = nextCount - 1;
            if (nextSlotIndex < machineSlots.Count)
            {
                TransferMachineSlot slot = machineSlots[nextSlotIndex];
                bool hasBuildSeq = transferMachinePrefab != null && transferMachinePrefab.GetComponent<MachineBuildSequence>() != null;

                slot.SpawnMachine(transferMachinePrefab, dropWithParachute: !hasBuildSeq);

                if (hasBuildSeq)
                {
                    WallTransferMachine spawned = slot.GetComponentInChildren<WallTransferMachine>(true);
                    if (spawned != null && spawned.TryGetComponent<MachineBuildSequence>(out var buildSeq))
                    {
                        buildSeq.PlayBuildAnimation();
                    }
                }
            }

            OnTransferMachinePurchased?.Invoke();
            return true;
        }

        return false;
    }
    #endregion
}