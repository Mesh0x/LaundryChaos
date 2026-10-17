using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CrowManager : MonoBehaviour
{
    public static CrowManager Instance { get; private set; }

    [Header("Karga Prefab'i")]
    [Tooltip("CrowController bileşeni içeren karga prefab'i")]
    [SerializeField] private GameObject crowPrefab;

    [Header("Uçuş / Doğma Alanı")]
    [SerializeField] private Vector2 spawnAreaMin = new Vector2(-6f, 2.5f);
    [SerializeField] private Vector2 spawnAreaMax = new Vector2(6f, 4.5f);

    private readonly List<GameObject> _activeCrows = new List<GameObject>();

    private void Awake()
    {
        if (Instance != null && Instance != this) 
        { 
            Debug.LogWarning("<color=red>[CrowManager]</color> Sahnede birden fazla CrowManager var! Biri siliniyor.");
            Destroy(gameObject); 
            return; 
        }
        Instance = this;
    }

    private IEnumerator Start()
    {
        // Yöneticilerin PlayerPrefs'ten verileri tamamen belleğe alması için kısa bir süre bekle
        yield return new WaitForSeconds(0.15f);

        Debug.Log("<color=cyan>[CrowManager]</color> Start tetiklendi, kargalar kontrol ediliyor...");
        UpdateCrowCount();
    }

    public void UpdateCrowCount()
    {
        // 1. Prefab Kontrolü
        if (crowPrefab == null)
        {
            Debug.LogError("<color=red>[CrowManager HATA]</color> Inspector'da 'crowPrefab' slotu BOŞ! Karga üretilemiyor.");
            return;
        }

        int targetCount = 0;
        string source = "Yok";

        // 2. SkillTreeManager veya Builder üzerinden EffectType sorgusu
        if (SkillTreeManager.Instance != null)
        {
            targetCount = SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.CrowCount);
            if (targetCount > 0) source = "SkillTreeManager (EffectType: CrowCount)";
        }

        // 3. PlayerPrefs Fallback Kontrolleri (Tüm olası anahtar kombinasyonları)
        if (targetCount <= 0)
        {
            string[] possibleKeys = new string[] 
            { 
                "SkillLevel_CrowCount", 
                "SkillLevel_Skill_CrowCount",
                "SkillLevel_45",
                "Level_CrowCount", 
                "Level_Skill_CrowCount",
                "CrowCount"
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

        Debug.Log($"<color=yellow>[CrowManager Durum]</color> Hedef Karga: <b>{targetCount}</b> (Kaynak: {source}) | Şu Anki Aktif Karga: {_activeCrows.Count}");

        if (targetCount <= 0)
        {
            Debug.LogWarning("<color=orange>[CrowManager UYARI]</color> Hedef karga sayısı 0 olarak okundu. Skill Tree'de satın alındıysa PlayerPrefs anahtarı eşleşmiyor.");
            return;
        }

        // 4. Doğurma Döngüsü
        int spawnedThisBatch = 0;
        while (_activeCrows.Count < targetCount)
        {
            Vector3 randomSpawnPos = new Vector3(
                Random.Range(spawnAreaMin.x, spawnAreaMax.x),
                Random.Range(spawnAreaMin.y, spawnAreaMax.y),
                0f
            );

            GameObject newCrow = Instantiate(crowPrefab, randomSpawnPos, Quaternion.identity, transform);
            _activeCrows.Add(newCrow);
            spawnedThisBatch++;
        }

        Debug.Log($"<color=green>[CrowManager BAŞARILI]</color> {spawnedThisBatch} yeni karga sahneye eklendi. Toplam Karga Sayısı: {_activeCrows.Count}");

        // Seviye azalmışsa fazlalıkları kaldır
        while (_activeCrows.Count > targetCount)
        {
            int lastIndex = _activeCrows.Count - 1;
            if (_activeCrows[lastIndex] != null) Destroy(_activeCrows[lastIndex]);
            _activeCrows.RemoveAt(lastIndex);
        }
    }

    [ContextMenu("Test: Zorla 1 Karga Doğur")]
    public void ForceSpawnDebugCrow()
    {
        if (crowPrefab == null) { Debug.LogError("Prefab boş!"); return; }
        Vector3 pos = new Vector3(Random.Range(spawnAreaMin.x, spawnAreaMax.x), Random.Range(spawnAreaMin.y, spawnAreaMax.y), 0f);
        GameObject c = Instantiate(crowPrefab, pos, Quaternion.identity, transform);
        _activeCrows.Add(c);
        Debug.Log("<color=magenta>[DEBUG]</color> Manuel test kargası doğuruldu!");
    }
}