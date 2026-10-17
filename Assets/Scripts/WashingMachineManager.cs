using System.Collections.Generic;
using UnityEngine;

public class WashingMachineManager : MonoBehaviour
{
    public static WashingMachineManager Instance { get; private set; }

    [Header("Makineler")]
    [SerializeField] private WashingMachine primaryMachine;
    [SerializeField] private WashingMachine secondaryMachine;

    public bool IsMachineFull
    {
        get
        {
            if (IsSecondMachineUnlocked())
            {
                bool primaryFull = primaryMachine == null || primaryMachine.IsMachineFull;
                bool secondaryFull = secondaryMachine == null || secondaryMachine.IsMachineFull;
                return primaryFull && secondaryFull;
            }
            return primaryMachine == null || primaryMachine.IsMachineFull;
        }
    }

    public Transform MachineTarget
    {
        get
        {
            WashingMachine target = GetAvailableMachine();
            return target != null ? target.MachineTarget : (primaryMachine != null ? primaryMachine.MachineTarget : transform);
        }
    }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    private void OnEnable()
    {
        SkillTreeManager.OnSkillDataReady += HandleSkillDataReady;

        if (SkillTreeManager.Instance != null)
        {
            HandleSkillDataReady();
        }
    }

    private void OnDisable()
    {
        SkillTreeManager.OnSkillDataReady -= HandleSkillDataReady;
    }

    private void HandleSkillDataReady()
    {
        CheckSecondMachineStatus();
        RefreshAllMachineDisplays();
    }

    private void Start()
    {
        CheckSecondMachineStatus();
        RefreshAllMachineDisplays();
    }

    public void CheckSecondMachineStatus()
    {
        if (secondaryMachine != null)
        {
            bool unlocked = IsSecondMachineUnlocked();
            secondaryMachine.gameObject.SetActive(unlocked);
            if (unlocked) secondaryMachine.UpdateDisplay();
        }
    }

    public void RefreshAllMachineDisplays()
    {
        if (primaryMachine != null) primaryMachine.UpdateDisplay();
        if (secondaryMachine != null && secondaryMachine.gameObject.activeSelf) secondaryMachine.UpdateDisplay();
    }

    private bool IsSecondMachineUnlocked()
    {
        if (SkillTreeManager.Instance == null) return false;
        return SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.SecondMachine) > 0;
    }

    public bool TryReserveSlotOnAvailableMachine(out Transform targetTransform)
    {
        targetTransform = null;

        if (primaryMachine != null && primaryMachine.TryReserveMachineSlot())
        {
            targetTransform = primaryMachine.MachineTarget;
            return true;
        }

        if (IsSecondMachineUnlocked() && secondaryMachine != null && secondaryMachine.TryReserveMachineSlot())
        {
            targetTransform = secondaryMachine.MachineTarget;
            return true;
        }

        return false;
    }

    public WashingMachine GetAvailableMachine()
    {
        if (primaryMachine != null && primaryMachine.CanAcceptLaundry)
            return primaryMachine;

        if (IsSecondMachineUnlocked() && secondaryMachine != null && secondaryMachine.CanAcceptLaundry)
            return secondaryMachine;

        return primaryMachine;
    }

    // YENİ: Hem parayı hem de kirlilik değerini hedeflenen makineye geçirir
    public bool TryAddLaundry(int cashValue = 5, float dirtinessValue = 15f)
    {
        WashingMachine target = GetAvailableMachine();
        if (target != null && target.CanAcceptLaundry)
        {
            return target.TryAddLaundry(cashValue, dirtinessValue); // WashingMachine içindeki metot güncellendi!
        }
        return false;
    }

    public bool ForceStartWash()
    {
        if (primaryMachine != null && primaryMachine.ForceStartWash()) return true;
        if (IsSecondMachineUnlocked() && secondaryMachine != null && secondaryMachine.ForceStartWash()) return true;
        return false;
    }
}