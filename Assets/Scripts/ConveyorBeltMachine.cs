using System.Collections.Generic;
using UnityEngine;

public class ConveyorBeltMachine : MonoBehaviour
{
    public static ConveyorBeltMachine Instance { get; private set; }

    [Header("Kilit / Oda Durumu")]
    [SerializeField] private bool isUnlockedByDefault = false;
    private bool _isUnlocked = false;
    public bool IsUnlocked => _isUnlocked;

    [Header("Sprite Animasyonu (6 Frame)")]
    [SerializeField] private SpriteRenderer beltRenderer;
    [SerializeField] private Sprite[] beltFrames; // 6 frame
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

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (beltRenderer == null) beltRenderer = GetComponent<SpriteRenderer>();

        RecalculateTrackMetrics();
    }

    private void Start()
    {
        _isUnlocked = PlayerPrefs.GetInt("ConveyorBelt_Unlocked", isUnlockedByDefault ? 1 : 0) == 1;
    }

    public void SetUnlocked(bool unlocked)
    {
        _isUnlocked = unlocked;
        PlayerPrefs.SetInt("ConveyorBelt_Unlocked", unlocked ? 1 : 0);
        PlayerPrefs.Save();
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
    /// Çamaşır tünel girişine vardığında buraya girer ve bant üzerinde aşağı kayar.
    /// </summary>
    public void ReceiveLaundryFromIron(LaundryBomb laundry)
    {
        if (laundry == null) return;

        // 1. ÇAMAŞIRIN TÜM İÇ MOTORUNU SUSTUR (Kopyalanma/Çakışma Önleyici)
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
        
        // Çamaşırın X ekseninde hafif saçılmasını sağla (doğal dursun)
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

        // 1. Bant boşsa motoru dinlendir
        if (count == 0)
        {
            if (motorSmokePS != null && motorSmokePS.isPlaying) motorSmokePS.Stop();
            if (beltLoopAudio != null && beltLoopAudio.isPlaying) beltLoopAudio.Stop();
            return;
        }

        // 2. 6 Frame Sprite Döngüsü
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

        // 3. Çamaşırları Dikey Olarak Bant Boyunca Kaydır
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
                // Bandın sonuna ulaştı
                item.laundryTransform.position = exitPos;
                DeliverItemToNextStage(item.laundry);
                _activeItems.RemoveAt(i);
            }
            else
            {
                // Bant hattında yukarıdan aşağıya kayma
                float currentY = Mathf.Lerp(entryPos.y, exitPos.y, item.progress);
                item.laundryTransform.position = new Vector3(item.startX, currentY, entryPos.z - 0.05f); // Z offset ile bandın önüne bas
            }
        }
    }

  private void DeliverItemToNextStage(LaundryBomb laundry)
    {
        if (laundry == null) return;

        // 1. ÖNCELİK: Paketleme makinesi varsa üst hunisine aktar
        if (PackagingMachine.Instance != null)
        {
            PackagingMachine.Instance.ReceiveLaundryFromBelt(laundry);
            return;
        }

        // 2. Fallback: Eski teslimat alanı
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