using System;
using System.Collections.Generic;
using UnityEngine;

public class FabricatorManager : MonoBehaviour
{
    public static FabricatorManager Instance { get; private set; }

    [Header("Prefab & Spawn Noktaları")]
    [Tooltip("Sahnede üretilecek Fabricator Prefab'i")]
    [SerializeField] private GameObject fabricatorPrefab;

    [Tooltip("3 makinenin yerleşeceği 3 ayrı Spawn Noktası Transform'u (Sırasıyla: 1., 2., 3. Makine)")]
    [SerializeField] private Transform[] spawnPoints = new Transform[3];

    [Header("Market Satın Alma Fiyatları ($)")]
    [SerializeField] private int[] buyCosts = new int[3] { 25000, 75000, 200000 };

    private const string BoughtKey = "Bought_Fabricator_Count";
    private readonly List<DirtyLaundryFabricator> _spawnedFabricators = new List<DirtyLaundryFabricator>();

    public static event Action OnFabricatorPurchased;

    public int PurchasedCount => PlayerPrefs.GetInt(BoughtKey, 0);

    public int MaxAllowedBySkill
    {
        get
        {
            if (SkillTreeGraphBuilder1.Instance != null)
            {
                int lvl = SkillTreeGraphBuilder1.Instance.GetLevelByEffectType(SkillData.SkillEffectType.DirtyLaundryFabricator);
                if (lvl > 0) return lvl;
            }

            if (SkillTreeManager.Instance != null)
            {
                return SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.DirtyLaundryFabricator);
            }

            return 0;
        }
    }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    private void Start()
    {
        InitializeFabricators();
    }

    private void InitializeFabricators()
    {
        _spawnedFabricators.Clear();
        int purchased = PurchasedCount;

        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (spawnPoints[i] == null || fabricatorPrefab == null) continue;

            GameObject obj = Instantiate(fabricatorPrefab, spawnPoints[i].position, spawnPoints[i].rotation, spawnPoints[i]);
            if (obj.TryGetComponent<DirtyLaundryFabricator>(out var fab))
            {
                _spawnedFabricators.Add(fab);
                bool isActive = i < purchased;
                fab.SetOperating(isActive);

                if (isActive && obj.TryGetComponent<MachineBuildSequence>(out var buildSeq))
                {
                    buildSeq.ShowInstant();
                }
            }
        }
    }

    public bool TryBuyNextFabricator()
    {
        int current = PurchasedCount;

        if (current >= 3) return false;

        if (current >= MaxAllowedBySkill)
        {
            Debug.LogWarning("[FABRICATOR] Önce Skill Tree'den yeni seviyenin kilidini açmalısın!");
            return false;
        }

        int cost = buyCosts[Mathf.Clamp(current, 0, buyCosts.Length - 1)];

        if (GameManager.Instance != null && GameManager.Instance.SpendCash(cost))
        {
            int newCount = current + 1;
            PlayerPrefs.SetInt(BoughtKey, newCount);
            PlayerPrefs.Save();

            if (current < _spawnedFabricators.Count && _spawnedFabricators[current] != null)
            {
                DirtyLaundryFabricator targetFab = _spawnedFabricators[current];
                targetFab.SetOperating(true);

                if (targetFab.TryGetComponent<MachineBuildSequence>(out var buildSeq))
                {
                    buildSeq.PlayBuildAnimation();
                }
            }

            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayUpgradeSound();
            }

            OnFabricatorPurchased?.Invoke();
            Debug.Log($"<color=green>[FABRICATOR]</color> {newCount}. Çamaşır fırlatıcı makine kuruldu!");
            return true;
        }

        return false;
    }

    public int GetNextCost()
    {
        int current = PurchasedCount;
        if (current >= 3) return 0;
        return buyCosts[Mathf.Clamp(current, 0, buyCosts.Length - 1)];
    }

    public bool CanBuyNext()
    {
        int current = PurchasedCount;
        if (current >= 3) return false;
        if (current >= MaxAllowedBySkill) return false;
        return GameManager.Instance != null && GameManager.Instance.CurrentCash >= GetNextCost();
    }

    [ContextMenu("Test: Fabricator Satın Alımlarını Sıfırla")]
    public void ResetFabricatorsDebug()
    {
        PlayerPrefs.DeleteKey(BoughtKey);
        PlayerPrefs.Save();
        InitializeFabricators();
        OnFabricatorPurchased?.Invoke();
        Debug.Log("<color=yellow>[FABRICATOR]</color> Satın alım sayısı sıfırlandı!");
    }
}