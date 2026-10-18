using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GumThrowerManager : MonoBehaviour
{
    public static GumThrowerManager Instance { get; private set; }

    [Header("Çocuk Prefab'ı")]
    [Tooltip("GumThrower bileşeni içeren çocuk prefab'ı")]
    [SerializeField] private GameObject gumKidPrefab;

    [Header("Çocukların Duracağı Noktalar (Spawn Points)")]
    [Tooltip("Çocukların sahnede duracağı noktalar (Boşsa Manager'ın etrafında doğar)")]
    [SerializeField] private List<Transform> spawnPoints = new List<Transform>();

    [Header("Ortak Sakız Düşüş Noktaları (Zemin)")]
    [Tooltip("Sakızların düşeceği zemin noktalarını buraya sürükle.")]
    [SerializeField] private List<Transform> dropPoints = new List<Transform>();

    private readonly List<GameObject> _activeKids = new List<GameObject>();
    private int _currentKidCount = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this) 
        { 
            Debug.LogWarning("<color=red>[GumThrowerManager]</color> Sahnede birden fazla GumThrowerManager var! Biri siliniyor.");
            Destroy(gameObject); 
            return; 
        }
        Instance = this;
    }

    private IEnumerator Start()
    {
        yield return new WaitForSeconds(0.15f);
        Debug.Log("<color=magenta>[GumThrowerManager]</color> Start tetiklendi, çocuklar kontrol ediliyor...");
        UpdateKidCount();
    }

    private void OnEnable()
    {
        SkillTreeManager.OnSkillDataReady += UpdateKidCount;
    }

    private void OnDisable()
    {
        SkillTreeManager.OnSkillDataReady -= UpdateKidCount;
    }

    private void Update()
    {
        // Canlı seviye takibi
        int target = GetTargetCount();
        if (target != _currentKidCount)
        {
            _currentKidCount = target;
            UpdateKidCount();
        }
    }

    private int GetTargetCount()
    {
        int targetCount = 0;

        // 1. SkillTreeManager veya Builder üzerinden kontrol (Karganın birebir aynısı)
        if (SkillTreeManager.Instance != null)
        {
            targetCount = SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.GumKidCount);
        }

        // 2. PlayerPrefs Fallback Kontrolleri (Karganın birebir aynısı)
        if (targetCount <= 0)
        {
            string[] possibleKeys = new string[] 
            { 
                "SkillLevel_GumKidCount", 
                "SkillLevel_Skill_GumKidCount",
                "SkillLevel_50",
                "Level_GumKidCount", 
                "Level_Skill_GumKidCount",
                "Skill_Effect_GumKidCount",
                "GumKidCount"
            };

            foreach (var key in possibleKeys)
            {
                if (PlayerPrefs.HasKey(key) && PlayerPrefs.GetInt(key) > 0)
                {
                    targetCount = PlayerPrefs.GetInt(key);
                    break;
                }
            }
        }

        return targetCount;
    }

    [ContextMenu("Çocuk Sayısını Güncelle / Doğur")]
    public void UpdateKidCount()
    {
        // 1. Prefab Kontrolü
        if (gumKidPrefab == null)
        {
            Debug.LogError("<color=red>[GumThrowerManager HATA]</color> Inspector'da 'gumKidPrefab' slotu BOŞ! Çocuk üretilemiyor.");
            return;
        }

        int targetCount = 0;
        string source = "Yok";

        if (SkillTreeManager.Instance != null)
        {
            targetCount = SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.GumKidCount);
            if (targetCount > 0) source = "SkillTreeManager (EffectType: GumKidCount)";
        }

        if (targetCount <= 0)
        {
            string[] possibleKeys = new string[] 
            { 
                "SkillLevel_GumKidCount", 
                "SkillLevel_Skill_GumKidCount",
                "SkillLevel_50",
                "Level_GumKidCount", 
                "Level_Skill_GumKidCount",
                "Skill_Effect_GumKidCount",
                "GumKidCount"
            };

            foreach (var key in possibleKeys)
            {
                if (PlayerPrefs.HasKey(key) && PlayerPrefs.GetInt(key) > 0)
                {
                    targetCount = PlayerPrefs.GetInt(key);
                    source = $"PlayerPrefs Key: '{key}'";
                    break;
                }
            }
        }

        Debug.Log($"<color=pink>[GumThrowerManager Durum]</color> Hedef Çocuk: <b>{targetCount}</b> (Kaynak: {source}) | Şu Anki Aktif: {_activeKids.Count}");

        if (targetCount <= 0)
        {
            Debug.LogWarning("<color=orange>[GumThrowerManager UYARI]</color> Hedef çocuk sayısı 0 okundu. Skill Tree'de satın alındıysa PlayerPrefs anahtarı eşleşmiyor.");
            return;
        }

        // 2. Doğurma Döngüsü
        int spawnedThisBatch = 0;
        while (_activeKids.Count < targetCount)
        {
            int idx = _activeKids.Count;
            Vector3 spawnPos = transform.position;

            // Eğer listede spawn point varsa oraya koy, yoksa yan yana diz
            if (spawnPoints != null && spawnPoints.Count > idx && spawnPoints[idx] != null)
            {
                spawnPos = spawnPoints[idx].position;
            }
            else
            {
                spawnPos += new Vector3(idx * 1.2f, 0f, 0f);
            }

            GameObject newKid = Instantiate(gumKidPrefab, spawnPos, Quaternion.identity, transform);
            _activeKids.Add(newKid);
            spawnedThisBatch++;
        }

        if (spawnedThisBatch > 0)
        {
            Debug.Log($"<color=green>[GumThrowerManager BAŞARILI]</color> {spawnedThisBatch} yeni çocuk sahneye eklendi. Toplam: {_activeKids.Count}");
        }

        // Seviye azalmışsa fazlalıkları temizle
        while (_activeKids.Count > targetCount)
        {
            int lastIndex = _activeKids.Count - 1;
            if (_activeKids[lastIndex] != null) Destroy(_activeKids[lastIndex]);
            _activeKids.RemoveAt(lastIndex);
        }
    }

    public Vector3 GetRandomDropPosition(Vector3 fallbackPosition)
    {
        if (dropPoints != null && dropPoints.Count > 0)
        {
            int startIndex = Random.Range(0, dropPoints.Count);
            for (int i = 0; i < dropPoints.Count; i++)
            {
                int index = (startIndex + i) % dropPoints.Count;
                if (dropPoints[index] != null)
                {
                    return dropPoints[index].position;
                }
            }
        }

        return fallbackPosition + Vector3.down * 1.5f;
    }

    [ContextMenu("Test: Zorla 1 Çocuk Doğur")]
    public void ForceSpawnDebugKid()
    {
        if (gumKidPrefab == null) { Debug.LogError("Prefab boş!"); return; }
        Vector3 pos = transform.position + new Vector3(_activeKids.Count * 1.2f, 0f, 0f);
        GameObject kid = Instantiate(gumKidPrefab, pos, Quaternion.identity, transform);
        _activeKids.Add(kid);
        Debug.Log("<color=magenta>[DEBUG]</color> Manuel test çocuğu doğuruldu!");
    }
}