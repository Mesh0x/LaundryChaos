using UnityEngine;

public class IronedDeliveryZone : MonoBehaviour
{
    public static IronedDeliveryZone Instance { get; private set; }

    [Header("Hedef Alan")]
    [Tooltip("Çamaşırların teslim edileceği nokta")]
    [SerializeField] private Transform targetPoint;

    [Header("Alan Yayılımı (Gizmo)")]
    [SerializeField] private bool useScatterArea = true;
    [SerializeField] private Vector2 areaSize = new Vector2(2f, 1.5f);

    [Header("Görsel / Ses")]
    [SerializeField] private ParticleSystem deliverSteamPS;
    [SerializeField] private AudioSource deliverAudio;

    public Transform TargetPoint => targetPoint != null ? targetPoint : transform;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (targetPoint == null) targetPoint = transform;
    }

    /// <summary>
    /// Çamaşırın ineceği hedef noktayı verir (Scatter açıksa alan içinde rastgele)
    /// </summary>
    public Vector3 GetDeliveryPosition()
    {
        if (!useScatterArea) return TargetPoint.position;

        float rx = Random.Range(-areaSize.x * 0.5f, areaSize.x * 0.5f);
        float ry = Random.Range(-areaSize.y * 0.5f, areaSize.y * 0.5f);
        return TargetPoint.position + new Vector3(rx, ry, 0f);
    }

    public void OnLaundryArrived(GameObject laundryObj, LaundryData data)
    {
        if (deliverSteamPS != null) deliverSteamPS.Play();
        if (deliverAudio != null) deliverAudio.Play();

        // İleride buraya paketleme, raf istifleme veya bot alma mekanikleri bağlanacak
        Debug.Log($"<color=green>[IronedDeliveryZone]</color> Ütülü kıyafet alana ulaştı!");
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.75f); // Camgöbeği alan
        Vector3 center = targetPoint != null ? targetPoint.position : transform.position;
        Gizmos.DrawWireCube(center, new Vector3(areaSize.x, areaSize.y, 0.1f));
    }
}