using UnityEngine;

[CreateAssetMenu(fileName = "NewLaundryData", menuName = "Laundromat/Laundry Data")]
public class LaundryData : ScriptableObject
{
    [Header("Laundry Info")]
    public string laundryName;
    public int cashValue = 10;

    [Header("Visuals")]
    public GameObject prefab;

    [Header("Color Customization")]
    public bool randomizeColor = false;

    [Header("Unlock & Spawn Settings")]
    [Tooltip("İlk çorap vb. için true yap, sonradan açılacaklar false")]
    [SerializeField] private bool defaultUnlocked = false;

    public int unlockCost = 100;

    [Range(1, 1000)]
    public int spawnWeight = 100;

    [Header("Kirlilik Ayarı")]
    [Range(1f, 20f)] public float baseDirtiness = 2f;

    // KESİN VE SABİT SAVE/LOAD
    public bool isUnlocked
    {
        get
        {
            if (defaultUnlocked) return true;

            string key = GetSaveKey();
            int val = PlayerPrefs.GetInt(key, 0);
            return val == 1;
        }
        set
        {
            string key = GetSaveKey();
            PlayerPrefs.SetInt(key, value ? 1 : 0);
            PlayerPrefs.Save();
            Debug.Log($"<color=green>[LaundryData SAVE]</color> '{key}' kaydedildi -> Değer: {(value ? 1 : 0)}");
        }
    }

    public string GetSaveKey()
    {
        // laundryName boşsa dosya adını al, boşlukları temizle
        string cleanName = !string.IsNullOrWhiteSpace(laundryName) ? laundryName.Trim() : name.Trim();
        return "Unlocked_Laundry_" + cleanName;
    }
}