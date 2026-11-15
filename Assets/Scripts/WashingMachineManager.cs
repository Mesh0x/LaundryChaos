using System;
using System.Collections.Generic;
using UnityEngine;

public class WashingMachineManager : MonoBehaviour
{
    public static WashingMachineManager Instance { get; private set; }

    public static event Action OnMachineBought;

    [Header("Çoklu Makine Listesi")]
    [Tooltip("Sahnede kaç makine varsa sırayla buraya sürükle bırak.")]
    [SerializeField] private List<WashingMachine> machines = new List<WashingMachine>();

    [Header("Eski Referanslar (Geriye Dönük Uyumluluk)")]
    [SerializeField] private WashingMachine primaryMachine;
    [SerializeField] private WashingMachine secondaryMachine;

    public int BoughtMachineCount => PlayerPrefs.GetInt("Bought_Machines", 1);

    public bool HasAvailableSlot()
    {
        return !IsMachineFull && GetAvailableMachine() != null;
    }

    public bool IsMachineFull
    {
        get
        {
            for (int i = 0; i < machines.Count; i++)
            {
                WashingMachine m = machines[i];
                if (m != null && m.gameObject.activeInHierarchy && !m.IsMachineFull)
                {
                    return false;
                }
            }
            return true;
        }
    }

    public Transform MachineTarget
    {
        get
        {
            WashingMachine target = GetAvailableMachine();
            if (target != null) return target.MachineTarget;
            if (machines.Count > 0 && machines[0] != null) return machines[0].MachineTarget;
            return transform;
        }
    }

    public IReadOnlyList<WashingMachine> AllMachines => machines;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        SyncLegacyMachineReferences();
    }

    private void SyncLegacyMachineReferences()
    {
        if (primaryMachine != null && !machines.Contains(primaryMachine))
            machines.Insert(0, primaryMachine);

        if (secondaryMachine != null && !machines.Contains(secondaryMachine))
            machines.Add(secondaryMachine);
    }

    private void OnEnable()
    {
        SkillTreeManager.OnSkillDataReady += HandleSkillDataReady;
        if (SkillTreeManager.Instance != null) HandleSkillDataReady();
    }

    private void OnDisable()
    {
        SkillTreeManager.OnSkillDataReady -= HandleSkillDataReady;
    }

    private void HandleSkillDataReady()
    {
        ApplyMachineVisibility(newlyUnlockedIndex: -1);
        RefreshAllMachineDisplays();
    }

    private void Start()
    {
        ApplyMachineVisibility(newlyUnlockedIndex: -1);
        RefreshAllMachineDisplays();
    }

    public void ApplyMachineVisibility(int newlyUnlockedIndex = -1)
    {
        int boughtCount = BoughtMachineCount;
        for (int i = 0; i < machines.Count; i++)
        {
            if (machines[i] != null)
            {
                bool active = i < boughtCount;
                machines[i].gameObject.SetActive(active);

                if (active && machines[i].TryGetComponent<MachineBuildSequence>(out var buildSeq))
                {
                    if (i == newlyUnlockedIndex) buildSeq.PlayBuildAnimation();
                    else buildSeq.ShowInstant();
                }
            }
        }
    }

    public void BuyNextMachineSlot()
    {
        int currentCount = BoughtMachineCount;
        if (currentCount < machines.Count)
        {
            PlayerPrefs.SetInt("Bought_Machines", currentCount + 1);
            PlayerPrefs.Save();
            ApplyMachineVisibility(newlyUnlockedIndex: currentCount);
            RefreshAllMachineDisplays();
            OnMachineBought?.Invoke();
        }
    }

    public void RefreshAllMachineDisplays()
    {
        for (int i = 0; i < machines.Count; i++)
        {
            if (machines[i] != null && machines[i].gameObject.activeInHierarchy)
            {
                machines[i].UpdateDisplay();
            }
        }
    }

    public bool TryReserveSlotOnAvailableMachine(out WashingMachine reservedMachine, out Transform targetTransform)
    {
        reservedMachine = null;
        targetTransform = null;

        for (int i = 0; i < machines.Count; i++)
        {
            WashingMachine m = machines[i];
            if (m != null && m.gameObject.activeInHierarchy && m.TryReserveMachineSlot())
            {
                reservedMachine = m;
                targetTransform = m.MachineTarget;
                return true;
            }
        }
        return false;
    }

    public bool TryReserveSlotOnAvailableMachine(out Transform targetTransform)
    {
        return TryReserveSlotOnAvailableMachine(out _, out targetTransform);
    }

    public WashingMachine GetAvailableMachine()
    {
        for (int i = 0; i < machines.Count; i++)
        {
            WashingMachine m = machines[i];
            if (m != null && m.gameObject.activeInHierarchy && m.CanAcceptLaundry)
            {
                return m;
            }
        }
        return null;
    }

    public bool TryAddLaundry(int cashValue = 5, float dirtinessValue = 2f)
    {
        return TryAddLaundry(null, cashValue, dirtinessValue, null);
    }

    public bool TryAddLaundry(LaundryData data, int cashValue, float dirtinessValue, GameObject physicalInstance)
    {
        WashingMachine target = GetAvailableMachine();
        if (target != null)
        {
            return target.TryAddLaundry(data, cashValue, dirtinessValue, physicalInstance);
        }
        return false;
    }

    public bool ForceStartWash()
    {
        for (int i = 0; i < machines.Count; i++)
        {
            WashingMachine m = machines[i];
            if (m != null && m.gameObject.activeInHierarchy && m.ForceStartWash())
            {
                return true;
            }
        }
        return false;
    }
}