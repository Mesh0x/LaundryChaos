using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class CharacterManager : MonoBehaviour
{
    public static CharacterManager Instance { get; private set; }

    [Header("Oyundaki Karakter Kimlikleri")]
    public List<CharacterTypeData> characterTypes = new List<CharacterTypeData>();

    [Header("Spawn Ayarları")]
    [SerializeField] private float minSpawnX = -2f;
    [SerializeField] private float maxSpawnX = 2f;
    [SerializeField] private float defaultGroundY = -7.98f;

    private int _currentSortingOrder = 10;
    public static event Action<string, int> OnAnyCharacterCostChanged;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    private void Start()
    {
        LoadAndSpawnSavedCharacters();
    }

    private CharacterTypeData FindTypeData(string typeId)
    {
        if (characterTypes == null || string.IsNullOrWhiteSpace(typeId)) return null;

        return characterTypes.Find(t => t != null && 
            string.Equals(t.typeId?.Trim(), typeId.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public int GetCurrentCost(string typeId)
    {
        CharacterTypeData data = FindTypeData(typeId);
        if (data == null) return 150;

        int count = PlayerPrefs.GetInt($"Count_{data.typeId}", 0);
        float multiplier = data.costMultiplier > 1f ? data.costMultiplier : 1.35f;
        int baseC = data.baseCost > 0 ? data.baseCost : 150;

        return Mathf.RoundToInt(baseC * Mathf.Pow(multiplier, count));
    }

    public void BuyCharacter(string typeId)
    {
        Debug.Log($"<color=cyan>[1. ADIM]</color> BuyCharacter çağrıldı: '{typeId}'");

        CharacterTypeData data = FindTypeData(typeId);
        if (data == null)
        {
            Debug.LogError($"<color=red>[HATA]</color> '{typeId}' kimliğine ait CharacterTypeData bulunamadı! Listede var mı kontrol et.");
            return;
        }

        if (GameManager.Instance == null)
        {
            Debug.LogError("<color=red>[HATA]</color> GameManager.Instance NULL!");
            return;
        }

        int cost = GetCurrentCost(typeId);
        Debug.Log($"<color=cyan>[2. ADIM]</color> Fiyat: {cost}, Mevcut Para: {GameManager.Instance.CurrentCash}");

        if (GameManager.Instance.SpendCash(cost))
        {
            Debug.Log("<color=green>[3. ADIM]</color> Para başarıyla harcandı! Karakter üretiliyor...");

            int count = PlayerPrefs.GetInt($"Count_{data.typeId}", 0);
            PlayerPrefs.SetInt($"Count_{data.typeId}", count + 1);
            PlayerPrefs.Save();

            SpawnCharacterInstance(data);
            
            OnAnyCharacterCostChanged?.Invoke(data.typeId, GetCurrentCost(data.typeId));
        }
        else
        {
            Debug.LogWarning("<color=yellow>[UYARI]</color> Para yetersiz olduğu için SpendCash false döndü!");
        }
    }

    private void SpawnCharacterInstance(CharacterTypeData data)
    {
        if (data == null || data.prefab == null) return;

        float randomX = Random.Range(minSpawnX, maxSpawnX);
        Vector3 spawnPos = new Vector3(randomX, defaultGroundY, 0f);

        GameObject obj = Instantiate(data.prefab, spawnPos, Quaternion.identity);
        obj.name = $"{data.typeId}_{Time.time}";

        if (obj.TryGetComponent<ThrowLaundry>(out ThrowLaundry thrower))
        {
            thrower.typeData = data;
            thrower.ResetTimer(); // DÜZELTME: Doğar doğmaz senkron hızda başlatır
        }

        SpriteRenderer[] renderers = obj.GetComponentsInChildren<SpriteRenderer>(true);
        if (renderers != null && renderers.Length > 0)
        {
            _currentSortingOrder++;
            foreach (var sr in renderers)
            {
                sr.enabled = true;
                sr.sortingOrder = _currentSortingOrder;
            }
        }
    }

    private void LoadAndSpawnSavedCharacters()
    {
        if (characterTypes == null) return;

        foreach (var data in characterTypes)
        {
            if (data == null) continue;

            int count = PlayerPrefs.GetInt($"Count_{data.typeId}", 0);
            for (int i = 0; i < count; i++)
            {
                SpawnCharacterInstance(data);
            }
            OnAnyCharacterCostChanged?.Invoke(data.typeId, GetCurrentCost(data.typeId));
        }
    }
}