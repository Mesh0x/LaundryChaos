using System.Collections.Generic;
using UnityEngine;

public class IronedDeliveryZone : MonoBehaviour
{
    public static IronedDeliveryZone Instance { get; private set; }

    [Header("3 Bant Giriş Referansları")]
    [Tooltip("Sahnede bulunan konveyör bantlarını buraya sürükle. Çamaşır kendine en yakın olan açık ve müsait banda uçar.")]
    [SerializeField] private List<ConveyorBeltMachine> conveyorBelts = new List<ConveyorBeltMachine>();

    [Header("Yedek Teslimat / Bekleme Alanı (Tüm Bantlar Dolu veya Kilitliyse)")]
    [SerializeField] private Transform targetPoint;

    [Header("Alan Yayılımı (Gizmo)")]
    [SerializeField] private bool useScatterArea = true;
    [SerializeField] private Vector2 areaSize = new Vector2(2f, 1.5f);

    [Header("Performans & Dağıtım Ayarları")]
    [Tooltip("Bekleyen çamaşırların ne sıklıkla kontrol edileceği (saniye)")]
    [SerializeField] private float dispatchInterval = 0.2f;
    [Tooltip("Tek seferde aynı karede en fazla kaç çamaşır banta fırlatılsın (FPS düşüşünü önler)")]
    [SerializeField] private int maxDispatchesPerTick = 3;

    [Header("Görsel / Ses")]
    [SerializeField] private ParticleSystem deliverSteamPS;
    [SerializeField] private AudioSource deliverAudio;

    private struct WaitingItem
    {
        public LaundryBomb bomb;
        public Vector3 origin;
        public bool hasOrigin;
    }

    private readonly List<WaitingItem> _waitingIronedItems = new List<WaitingItem>(64);
    private float _dispatchTimer = 0f;
    private int _roundRobinIndex = 0;

    public Transform TargetPoint => targetPoint != null ? targetPoint : transform;

    // Inspector listesi doluysa onu, boşsa sahnedeki tüm bantları kullan
    private List<ConveyorBeltMachine> ActiveBelts =>
        (conveyorBelts != null && conveyorBelts.Count > 0) ? conveyorBelts : ConveyorBeltMachine.AllBelts;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (targetPoint == null) targetPoint = transform;
    }

    private void Update()
    {
        int count = _waitingIronedItems.Count;
        if (count == 0) return;

        _dispatchTimer += Time.deltaTime;
        if (_dispatchTimer < dispatchInterval) return;
        _dispatchTimer = 0f;

        int dispatchedThisTick = 0;

        for (int i = count - 1; i >= 0; i--)
        {
            WaitingItem w = _waitingIronedItems[i];
            if (w.bomb == null || !w.bomb.gameObject.activeInHierarchy)
            {
                _waitingIronedItems.RemoveAt(i);
                continue;
            }

            ConveyorBeltMachine belt = PickBelt(w.bomb.transform.position, w.origin, w.hasOrigin);
            if (belt != null)
            {
                w.bomb.FlyToConveyorBelt(belt);
                _waitingIronedItems.RemoveAt(i);

                dispatchedThisTick++;
                if (dispatchedThisTick >= maxDispatchesPerTick) break;
            }
            else
            {
                // Tüm bantlar dolu/kilitli; döngüyü kes
                break;
            }
        }
    }

    /// <summary>
    /// Bant seçimi: kaynak konum (ütü masası) biliniyorsa ona en yakın müsait bant,
    /// bilinmiyorsa (hepsi zone'da üst üste) müsait bantlar arasında sırayla dağıtım.
    /// </summary>
    private ConveyorBeltMachine PickBelt(Vector3 currentPos, Vector3 origin, bool hasOrigin)
    {
        if (hasOrigin) return GetClosestAvailableBelt(origin);
        return GetNextAvailableBeltRoundRobin();
    }

    private ConveyorBeltMachine GetNextAvailableBeltRoundRobin()
    {
        List<ConveyorBeltMachine> belts = ActiveBelts;
        int n = belts.Count;
        if (n == 0) return null;

        for (int k = 0; k < n; k++)
        {
            int idx = (_roundRobinIndex + k) % n;
            ConveyorBeltMachine belt = belts[idx];
            if (belt == null || !belt.CanAcceptLaundry) continue;

            _roundRobinIndex = (idx + 1) % n;
            return belt;
        }
        return null;
    }

    /// <summary>
    /// Verilen dünya konumuna (fromPosition) en yakın, kilidi açık ve kapasitesi dolmamış bandı bulur.
    /// </summary>
    public ConveyorBeltMachine GetClosestAvailableBelt(Vector3 fromPosition)
    {
        ConveyorBeltMachine bestBelt = null;
        float bestSqrDist = float.MaxValue;

        List<ConveyorBeltMachine> belts = ActiveBelts;
        int n = belts.Count;
        for (int i = 0; i < n; i++)
        {
            ConveyorBeltMachine belt = belts[i];
            if (belt == null || !belt.CanAcceptLaundry) continue;

            Vector3 entryPos = belt.EntryPoint.position;
            float dx = entryPos.x - fromPosition.x;
            float dy = entryPos.y - fromPosition.y;
            float sqrDist = (dx * dx) + (dy * dy);

            if (sqrDist < bestSqrDist)
            {
                bestSqrDist = sqrDist;
                bestBelt = belt;
            }
        }

        return bestBelt;
    }

    public ConveyorBeltMachine GetFirstAvailableBelt()
    {
        return GetClosestAvailableBelt(TargetPoint.position);
    }

    public Vector3 GetDeliveryPosition()
    {
        return GetDeliveryPosition(TargetPoint.position);
    }

    /// <summary>
    /// Ütü masasından çıkan çamaşırın kendi konumuna göre en yakın müsait bant girişini döndürür.
    /// </summary>
    public Vector3 GetDeliveryPosition(Vector3 fromPosition)
    {
        ConveyorBeltMachine closestBelt = GetClosestAvailableBelt(fromPosition);
        if (closestBelt != null)
        {
            return closestBelt.EntryPoint.position;
        }

        if (!useScatterArea) return TargetPoint.position;

        float rx = Random.Range(-areaSize.x * 0.5f, areaSize.x * 0.5f);
        float ry = Random.Range(-areaSize.y * 0.5f, areaSize.y * 0.5f);
        return TargetPoint.position + new Vector3(rx, ry, 0f);
    }

    /// <summary>
    /// ESKİ imza: kaynak konum yok. Çamaşırlar zone'da üst üste olduğu için bantlara sırayla dağıtır.
    /// </summary>
    public void OnLaundryArrived(GameObject laundryObj, LaundryData data)
    {
        HandleArrival(laundryObj, Vector3.zero, false);
    }

    /// <summary>
    /// YENİ imza: originPosition = çamaşırın çıktığı ütü masasının konumu. En yakın banta bunun göre gider.
    /// </summary>
    public void OnLaundryArrived(GameObject laundryObj, LaundryData data, Vector3 originPosition)
    {
        HandleArrival(laundryObj, originPosition, true);
    }

    private void HandleArrival(GameObject laundryObj, Vector3 origin, bool hasOrigin)
    {
        if (deliverSteamPS != null) deliverSteamPS.Play();
        if (deliverAudio != null) deliverAudio.Play();

        if (laundryObj != null && laundryObj.TryGetComponent<LaundryBomb>(out var bomb))
        {
            ConveyorBeltMachine belt = PickBelt(bomb.transform.position, origin, hasOrigin);
            if (belt != null)
            {
                bomb.FlyToConveyorBelt(belt);
            }
            else
            {
                for (int i = 0; i < _waitingIronedItems.Count; i++)
                    if (_waitingIronedItems[i].bomb == bomb) return;

                _waitingIronedItems.Add(new WaitingItem { bomb = bomb, origin = origin, hasOrigin = hasOrigin });
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.75f);
        Vector3 center = targetPoint != null ? targetPoint.position : transform.position;
        Gizmos.DrawWireCube(center, new Vector3(areaSize.x, areaSize.y, 0.1f));

        if (conveyorBelts != null)
        {
            Gizmos.color = Color.green;
            for (int i = 0; i < conveyorBelts.Count; i++)
            {
                if (conveyorBelts[i] != null && conveyorBelts[i].EntryPoint != null)
                {
                    Gizmos.DrawLine(center, conveyorBelts[i].EntryPoint.position);
                    Gizmos.DrawWireSphere(conveyorBelts[i].EntryPoint.position, 0.22f);
                }
            }
        }
    }
}