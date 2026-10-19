using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class MachineBreakdownManager : MonoBehaviour
{
    public static MachineBreakdownManager Instance { get; private set; }

    [Header("Denge Ayarları (Global Zamanlayıcı)")]
    [Tooltip("Arıza sistemi aktif mi?")]
    [SerializeField] private bool breakdownEnabled = true;

    [Tooltip("Bir arıza çözüldükten sonra en az kaç saniye yeni arıza çıkmaz? (Min 2 Dakika)")]
    [SerializeField] private float minCooldown = 120f;

    [Tooltip("En geç kaç saniye içinde yeni arıza patlar?")]
    [SerializeField] private float maxCooldown = 210f;

    [Header("Aynı Anda Maksimum Bozuk Makine Sayısı")]
    [SerializeField] private int maxSimultaneousBreakdowns = 1;

    private float _timer = 0f;
    private float _currentInterval;
    private readonly List<WashingMachine> _registeredMachines = new();

    public static event Action<WashingMachine> OnMachineBroken;
    public static event Action<WashingMachine> OnMachineRepaired;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        SetNextInterval();
    }

    private void Update()
    {
        if (!breakdownEnabled) return;

        // 1. Skill Durability Kontrolü: 5 Seviye ise ASLA bozulmaz!
        if (SkillTreeManager.Instance != null)
        {
            int durabilityLevel = SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.MachineDurability);
            if (durabilityLevel >= 5)
            {
                return; // Tam bağışıklık
            }
        }

        // Sahnedeki bozuk makine sayısı sınırı aştıysa yeni arıza üretme
        if (GetBrokenMachineCount() >= maxSimultaneousBreakdowns) return;

        _timer += Time.deltaTime;
        if (_timer >= _currentInterval)
        {
            _timer = 0f;
            SetNextInterval();
            TriggerRandomBreakdown();
        }
    }

    private void SetNextInterval()
    {
        float intervalBonus = 1f;
        // Seviye 1-4 arası arıza süre aralığını kademeli uzatır
        if (SkillTreeManager.Instance != null)
        {
            float reduction = SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.MachineDurability);
            intervalBonus += reduction * 1.5f; // Her seviye arızayı daha da geciktirir
        }

        _currentInterval = Random.Range(minCooldown, maxCooldown) * intervalBonus;
    }

    public void RegisterMachine(WashingMachine machine)
    {
        if (machine != null && !_registeredMachines.Contains(machine))
        {
            _registeredMachines.Add(machine);
        }
    }

    public void UnregisterMachine(WashingMachine machine)
    {
        _registeredMachines.Remove(machine);
    }

    private int GetBrokenMachineCount()
    {
        int count = 0;
        for (int i = 0; i < _registeredMachines.Count; i++)
        {
            if (_registeredMachines[i] != null && _registeredMachines[i].gameObject.activeInHierarchy && _registeredMachines[i].IsBroken)
            {
                count++;
            }
        }
        return count;
    }

    private void TriggerRandomBreakdown()
    {
        // Seviye 1-4 dayanıklılık şans koruması
        if (SkillTreeManager.Instance != null)
        {
            float durabilityReduction = SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.MachineDurability);
            if (Random.value < durabilityReduction)
            {
                Debug.Log("<color=green>[ARIZA ENGELLENDİ]</color> Güçlendirilmiş parçalar sayesinde arıza teğet geçti!");
                return;
            }
        }

        List<WashingMachine> eligibleMachines = new();

        for (int i = 0; i < _registeredMachines.Count; i++)
        {
            WashingMachine m = _registeredMachines[i];
            if (m != null && m.gameObject.activeInHierarchy && !m.IsBroken)
            {
                eligibleMachines.Add(m);
            }
        }

        if (eligibleMachines.Count == 0) return;

        WashingMachine target = eligibleMachines[Random.Range(0, eligibleMachines.Count)];
        target.SetBrokenState(true);

        OnMachineBroken?.Invoke(target);
        Debug.Log($"<color=red>[ARIZA YÖNETİCİSİ]</color> {target.name} bozuldu! Müdahale bekleniyor.");
    }

    public void NotifyMachineRepaired(WashingMachine machine)
    {
        OnMachineRepaired?.Invoke(machine);
        _timer = 0f;
        SetNextInterval();
    }
}