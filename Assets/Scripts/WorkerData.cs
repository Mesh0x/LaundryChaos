using UnityEngine;

[System.Serializable]
public class WorkerLevelData
{
    public int workerLevel = 1;

    [Tooltip("İşçinin ilk seviyedeki taban çamaşır atma aralığı (Saniye).")]
    [SerializeField] public float baseThrowInterval = 1.8f;
    
    [Tooltip("Her seviye atladığında fırlatma aralığının ne kadar kısalacağı.")]
    [SerializeField] public float speedUpgradeStep = 0.12f; 
    
    [Tooltip("İşçinin ulaşabileceği en hızlı fırlatma süresi (FPS ve yer limiti koruma sınırı).")]
    [SerializeField] public float minThrowIntervalLimit = 0.6f;

    /// <summary>
    /// Güncel seviyeye göre hesaplanmış fırlatma süresini döner
    /// </summary>
    public float GetCurrentInterval()
    {
        float calculatedInterval = baseThrowInterval - ((workerLevel - 1) * speedUpgradeStep);
        return Mathf.Max(calculatedInterval, minThrowIntervalLimit);
    }
}