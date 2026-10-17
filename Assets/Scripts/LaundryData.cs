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
    [Tooltip("Oyun başında açık mı? (İlk çamaşır için true, sonrakiler için false yap)")]
    public bool isUnlocked = false;

    [Tooltip("Bu çamaşırı açmak için gereken para miktarı")]
    public int unlockCost = 100;

    [Tooltip("Fırlatılma ihtimali ağırlığı")]
    [Range(1, 1000)]
    public int spawnWeight = 100;

    [Header("Kirlilik Ayarı (1:1 Deterjan)")]
    [Tooltip("Bu çamaşırın doğduğundaki net taban deterjan değeri")]
    [Range(1f, 20f)] public float baseDirtiness = 2f;
}