using UnityEngine;

[CreateAssetMenu(fileName = "NewUniversalData", menuName = "Tycoon/Universal Upgrade Data")]
public class ObjectData : ScriptableObject
{
    [Header("Obje Bilgileri")]
    public string objectName = "Yeni Obje";
    public int currentLevel = 0; 

    [System.Serializable]
    public struct UpgradeLevel
    {
        public string upgradeDescription; // Örn: "Kapasite Arttı!"
        public int upgradeCost;           // Bu seviyeye geçiş maliyeti
        
        [Header("Değerler (Sadece Gerekeni Doldur)")]
        public int capacityValue;         // Sepet/Makine kapasitesi
        public float speedOrTimeValue;    // İşçi fırlatma hızı veya yıkama süresi
        public bool isSpecialUnlocked;    // DirectToMachine gibi aç-kapat özellikleri
    }

    [Tooltip("Sıfırıncı index (Level 0) objenin başlangıç halidir.")]
    public UpgradeLevel[] levels;

    public UpgradeLevel Current => levels[Mathf.Clamp(currentLevel, 0, levels.Length - 1)];
    public UpgradeLevel Next => levels[Mathf.Clamp(currentLevel + 1, 0, levels.Length - 1)];
    public bool IsMaxLevel => currentLevel >= levels.Length - 1;

    public void LoadData(string saveKey) => currentLevel = PlayerPrefs.GetInt(saveKey, 0);
    
    public void SaveData(string saveKey)
    {
        PlayerPrefs.SetInt(saveKey, currentLevel);
        PlayerPrefs.Save();
    }
}