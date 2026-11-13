using System.Collections.Generic;
using UnityEngine;

public class ConveyorBeltMachine : MonoBehaviour
{
    public static readonly List<ConveyorBeltMachine> AllBelts = new List<ConveyorBeltMachine>();

    // KASITLI HATA: 3 bant var, tek "Instance" olamaz. Bunu kullanan her yer hep ilk banta gidiyordu.
    // Derleme hatası veren satırları bul ve IronedDeliveryZone.Instance.GetClosestAvailableBelt(konum) ile değiştir.
    [System.Obsolete("Birden fazla bant var, Instance kullanma. IronedDeliveryZone.Instance.GetClosestAvailableBelt(pos) kullan.", true)]
    public static ConveyorBeltMachine Instance => null;

    [Header("Kilit / Oda Durumu")]
    [SerializeField] private bool isUnlockedByDefault = false;
    private bool _isUnlocked = false;
    public bool IsUnlocked => _isUnlocked;

    [Header("Bağlı Paketleme Makinesi")]
    [SerializeField] private PackagingMachine targetPackagingMachine;

    [Header("Bant Kapasitesi")]
    [Tooltip("Aynı anda bant üstünde taşınabilecek maksimum çamaşır sayısı")]
    [SerializeField] private int maxBeltItems = 15;

    [Header("Sprite Animasyonu (6 Frame)")]
    [SerializeField] private SpriteRenderer beltRenderer;
    [SerializeField] private Sprite[] beltFrames;
    [SerializeField] private float fps = 12f;

    [Header("Bant Yolu (Yol Noktaları)")]
    [Tooltip("Tünelin içi / Çamaşırın ilk girdiği üst nokta")]
    [SerializeField] private Transform beltEntryNode;
    [Tooltip("Bandın bittiği alt nokta")]
    [SerializeField] private Transform beltExitNode;
    [SerializeField] private float beltSpeed = 2.8f;

    [Header("Görsel / Ses")]
    [SerializeField] private ParticleSystem motorSmokePS;
    [SerializeField] private AudioSource beltLoopAudio;

    private class ConveyorItem
    {
        public LaundryBomb laundry;
        public Transform laundryTransform;
        public float progress;
        public float startX;
    }

    private readonly List<ConveyorItem> _activeItems = new(32);
    private float _frameTimer = 0f;
    private int _currentFrame = 0;
    private float _trackDistance = 1f;

    public Transform EntryPoint => beltEntryNode != null ? beltEntryNode : transform;
    public Transform ExitPoint => beltExitNode != null ? beltExitNode : transform;

    public bool CanAcceptLaundry
    {
        get
        {
            if (!_isUnlocked || !gameObject.activeInHierarchy) return false;
            if (_activeItems.Count >= maxBeltItems) return false;
            if (targetPackagingMachine != null && !targetPackagingMachine.CanAcceptLaundry) return false;
            return true;
        }
    }

    private void Awake()
    {
        if (!AllBelts.Contains(this)) AllBelts.Add(this);

        if (beltRenderer == null) beltRenderer = GetComponent<SpriteRenderer>();
        if (targetPackagingMachine == null) targetPackagingMachine = GetComponentInParent<PackagingMachine>();

        RecalculateTrackMetrics();
    }

    private void OnDestroy()
    {
        AllBelts.Remove(this);
    }

    private void Start()
    {
        if (isUnlockedByDefault && !_isUnlocked)
        {
            SetUnlocked(true);
        }
    }

    public void SetUnlocked(bool unlocked)
    {
        _isUnlocked = unlocked;
        gameObject.SetActive(unlocked);
    }

    private void OnValidate()
    {
        RecalculateTrackMetrics();
    }

    private void RecalculateTrackMetrics()
    {
        if (beltEntryNode != null && beltExitNode != null)
        {
            _trackDistance = Vector3.Distance(beltEntryNode.position, beltExitNode.position);
            if (_trackDistance <= 0.001f) _trackDistance = 1f;
        }
    }

    /// <summary>
    /// ESKİSİ: listedeki İLK müsait bandı veriyordu, o yüzden hep 1. banta gidiyordu. Artık kullanılamaz.
    /// </summary>
    [System.Obsolete("Konuma bakmıyordu, hep ilk bandı veriyordu. GetClosestAvailableBelt(Vector3) kullan.", true)]
    public static ConveyorBeltMachine GetAvailableBelt() => null;

    /// <summary>
    /// Verilen konuma en yakın, açık ve kapasitesi müsait bandı bulur.
    /// </summary>
    public static ConveyorBeltMachine GetClosestAvailableBelt(Vector3 fromPosition)
    {
        ConveyorBeltMachine best = null;
        float bestSqr = float.MaxValue;

        for (int i = 0; i < AllBelts.Count; i++)
        {
            ConveyorBeltMachine belt = AllBelts[i];
            if (belt == null || !belt.CanAcceptLaundry) continue;

            Vector3 p = belt.EntryPoint.position;
            float dx = p.x - fromPosition.x;
            float dy = p.y - fromPosition.y;
            float sqr = dx * dx + dy * dy;

            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = belt;
            }
        }
        return best;
    }

    public void ReceiveLaundryFromIron(LaundryBomb laundry)
    {
        if (laundry == null) return;

        laundry.StopAllCoroutines();
        laundry.enabled = false;

        if (laundry.TryGetComponent<Rigidbody2D>(out var rb))
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        if (laundry.TryGetComponent<Collider2D>(out var col))
        {
            col.enabled = false;
        }

        Transform entry = beltEntryNode != null ? beltEntryNode : transform;

        float scatterX = Random.Range(-0.12f, 0.12f);
        Vector3 startWorldPos = entry.position + new Vector3(scatterX, 0f, 0f);

        laundry.transform.position = startWorldPos;
        laundry.transform.rotation = Quaternion.identity;
        laundry.gameObject.SetActive(true);

        _activeItems.Add(new ConveyorItem
        {
            laundry = laundry,
            laundryTransform = laundry.transform,
            progress = 0f,
            startX = startWorldPos.x
        });

        if (motorSmokePS != null && !motorSmokePS.isPlaying) motorSmokePS.Play();
        if (beltLoopAudio != null && !beltLoopAudio.isPlaying) beltLoopAudio.Play();
    }

    public void EnqueueToConveyor(LaundryBomb laundry) => ReceiveLaundryFromIron(laundry);

    private void Update()
    {
        int count = _activeItems.Count;

        if (count == 0)
        {
            if (motorSmokePS != null && motorSmokePS.isPlaying) motorSmokePS.Stop();
            if (beltLoopAudio != null && beltLoopAudio.isPlaying) beltLoopAudio.Stop();
            return;
        }

        if (beltFrames != null && beltFrames.Length > 0 && beltRenderer != null)
        {
            _frameTimer += Time.deltaTime;
            float frameInterval = 1f / Mathf.Max(1f, fps);

            if (_frameTimer >= frameInterval)
            {
                _frameTimer -= frameInterval;
                _currentFrame = (_currentFrame + 1) % beltFrames.Length;
                beltRenderer.sprite = beltFrames[_currentFrame];
            }
        }

        Vector3 entryPos = beltEntryNode != null ? beltEntryNode.position : transform.position;
        Vector3 exitPos = beltExitNode != null ? beltExitNode.position : transform.position;
        float progressDelta = (beltSpeed * Time.deltaTime) / _trackDistance;

        for (int i = count - 1; i >= 0; i--)
        {
            ConveyorItem item = _activeItems[i];

            if (item.laundry == null || item.laundryTransform == null || !item.laundry.gameObject.activeInHierarchy)
            {
                _activeItems.RemoveAt(i);
                continue;
            }

            item.progress += progressDelta;

            if (item.progress >= 1f)
            {
                // Bağlı makine şu an doluysa bant ucunda beklet
                PackagingMachine machine = targetPackagingMachine != null ? targetPackagingMachine : PackagingMachine.GetAvailableMachine();
                if (machine != null && !machine.CanAcceptLaundry)
                {
                    item.progress = 1f;
                    item.laundryTransform.position = new Vector3(item.startX, exitPos.y, entryPos.z - 0.05f);
                    continue;
                }

                item.laundryTransform.position = exitPos;
                DeliverItemToNextStage(item.laundry, machine);
                _activeItems.RemoveAt(i);
            }
            else
            {
                float currentY = Mathf.Lerp(entryPos.y, exitPos.y, item.progress);
                item.laundryTransform.position = new Vector3(item.startX, currentY, entryPos.z - 0.05f);
            }
        }
    }

    private void DeliverItemToNextStage(LaundryBomb laundry, PackagingMachine machine)
    {
        if (laundry == null) return;

        if (machine != null && machine.TryReceiveLaundry(laundry))
        {
            return;
        }

        if (IronedDeliveryZone.Instance != null)
        {
            IronedDeliveryZone.Instance.OnLaundryArrived(laundry.gameObject, laundry.ItemData);
        }
        else
        {
            laundry.enabled = true;
            if (laundry.TryGetComponent<Collider2D>(out var col)) col.enabled = true;
            if (laundry.TryGetComponent<Rigidbody2D>(out var rb)) rb.bodyType = RigidbodyType2D.Dynamic;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (beltEntryNode != null && beltExitNode != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(beltEntryNode.position, beltExitNode.position);
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(beltEntryNode.position, 0.2f);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(beltExitNode.position, 0.2f);
        }
    }
}