using UnityEngine;

public enum QuestObjectiveType
{
    CollectCash,      // Nakit kazan
    HireWorkers,      // İşçi işe al
    DryLaundries,     // Çamaşır kurut
    WashLaundries,    // Kirli çamaşır topla / yıka
    PackBoxes,        // Koli paketle
    UnlockRoom,       // Oda kilidi aç
    BuyMachines,      // Çamaşır makinesi al
    IronLaundries,    // Çamaşır ütüle
    CleanLaundries,   // Temiz çamaşır teslim et
    SendTrucks        // Kargo kamyonu gönder
}

[CreateAssetMenu(fileName = "NewQuest", menuName = "Tycoon/Quest Data")]
public class QuestData : ScriptableObject
{
    [Header("Görev Bilgileri")]
    public string questID;
    public string questTitle; // Örn: "50 Çamaşır Topla"

    [Header("Hedef ve Ödül Ağırlığı")]
    public QuestObjectiveType objectiveType;
    public int targetAmount = 10;
    [Tooltip("Rastgele verilecek Para veya Deterjan miktarının temel çarpanı")]
    public int baseRewardWeight = 50;

    [Header("Görseller (Sonra Eklenecek - Şimdilik Boş Kalabilir)")]
    [Tooltip("Bu göreve özel kart arka planı (Boşsa kartın varsayılan arka planı kullanılır)")]
    public Sprite customBackgroundSprite;
    [Tooltip("Bu göreve özel sol ikon (Boşsa ikon alanı otomatik gizlenir)")]
    public Sprite customIconSprite;

    [Header("Steam Achievement (Opsiyonel)")]
    [Tooltip("Steamworks'teki Achievement API Name (Örn: ACH_WASH_100). Boş bırakılırsa Steam'e göndermez.")]
    public string steamAchievementApiName;

    [Header("Dinamik Havuz Oda Şartı")]
    [Tooltip("0: Başlangıç, 1: Kurutma Odası, 2: Ütü Odası, 3: Paketleme, 4: Kamyon")]
    public int requiredRoomStage = 0;
    public bool isTutorialQuest = false;
}