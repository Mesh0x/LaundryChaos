using System.Collections;
using UnityEngine;
using TMPro;

public class PackagingMachine : MonoBehaviour
{
    public static PackagingMachine Instance { get; private set; }

    [Header("Kilit / Oda Durumu")]
    [SerializeField] private bool isUnlockedByDefault = false;
    private bool _isRoomUnlocked = false;
    public bool IsRoomUnlocked => _isRoomUnlocked;

    [Header("Paketleme Kapasitesi")]
    [SerializeField] private int requiredClothesPerBox = 25;

    [Header("Sürekli Çalışma Animasyonu (Kareler)")]
    [SerializeField] private SpriteRenderer machineRenderer;
    [SerializeField] private Sprite[] workingFrames;
    [SerializeField] private float baseFps = 10f;

    [Header("4 Aşamalı Yol Noktaları")]
    [SerializeField] private Transform entryPoint;
    [SerializeField] private Transform packingChamberPoint;
    [SerializeField] private Transform beltDropPoint;
    [SerializeField] private Transform conveyorExitPoint;

    [Header("Taban Süreler (Skill ile Hızlanır)")]
    [Tooltip("Hunide durup bekleme süresi")]
    [SerializeField] private float baseEntryWaitDuration = 0.45f;
    [Tooltip("Huniden hazneye çekilme süresi")]
    [SerializeField] private float baseSuckDuration = 0.28f;
    [Tooltip("Pres ve koli çıkarma süresi")]
    [SerializeField] private float basePressDuration = 0.65f;

    [Header("Sayaç & Prefab")]
    [SerializeField] private TextMeshPro counterText;
    [SerializeField] private GameObject boxPrefab;

    [Header("Ses & Partikül")]
    [SerializeField] private ParticleSystem packSteamPS;
    [SerializeField] private AudioSource packAudio;
    [SerializeField] private AudioSource dropSfx;

    private int _currentBatchCount = 0;
    private int _accumulatedCash = 0;
    private int _totalIronScore = 0;
    private bool _isDispensing = false;

    private float _frameTimer = 0f;
    private int _currentFrameIdx = 0;

    public Transform EntryPoint => entryPoint != null ? entryPoint : transform;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (machineRenderer == null) machineRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        _isRoomUnlocked = PlayerPrefs.GetInt("PackagingRoom_Unlocked", isUnlockedByDefault ? 1 : 0) == 1;
        UpdateCounterUI();
    }

    public void SetRoomUnlocked(bool unlocked)
    {
        _isRoomUnlocked = unlocked;
        PlayerPrefs.SetInt("PackagingRoom_Unlocked", unlocked ? 1 : 0);
        PlayerPrefs.Save();
        UpdateCounterUI();

        // Kilit açıldığında içeride 25 veya daha fazla birikmişse hemen paketle
        if (_isRoomUnlocked && _currentBatchCount >= requiredClothesPerBox && !_isDispensing)
        {
            StartCoroutine(DispenseBoxRoutine());
        }
    }

    private float GetSpeedMultiplier()
    {
        float bonus = 0f;
        if (SkillTreeManager.Instance != null)
        {
            bonus = SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.PackagingSpeed);
        }
        return 1f + bonus;
    }

    private void Update()
    {
        if (workingFrames != null && workingFrames.Length > 0 && machineRenderer != null)
        {
            _frameTimer += Time.deltaTime;
            float currentFps = baseFps * GetSpeedMultiplier();
            float interval = 1f / Mathf.Max(1f, currentFps);

            if (_frameTimer >= interval)
            {
                _frameTimer -= interval;
                _currentFrameIdx = (_currentFrameIdx + 1) % workingFrames.Length;
                machineRenderer.sprite = workingFrames[_currentFrameIdx];
            }
        }
    }

    public void ReceiveLaundryFromBelt(LaundryBomb laundry)
    {
        if (laundry == null) return;
        StartCoroutine(ProcessIncomingLaundry(laundry));
    }

    private IEnumerator ProcessIncomingLaundry(LaundryBomb laundry)
    {
        float speedMult = GetSpeedMultiplier();
        Transform tr = laundry.transform;
        Vector3 startPos = tr.position;
        Vector3 inPos = entryPoint != null ? entryPoint.position : transform.position + Vector3.up;
        Vector3 chamberPos = packingChamberPoint != null ? packingChamberPoint.position : transform.position;

        // 1. Girişe kavisli düşüş
        float elapsed = 0f;
        float dropDuration = 0.25f / speedMult;
        while (elapsed < dropDuration)
        {
            if (laundry == null) yield break;
            elapsed += Time.deltaTime;
            float t = elapsed / dropDuration;
            Vector3 linear = Vector3.Lerp(startPos, inPos, t);
            float arc = Mathf.Sin(t * Mathf.PI) * 0.25f;
            tr.position = new Vector3(linear.x, linear.y + arc, linear.z);
            yield return null;
        }

        tr.position = inPos;

        // 2. Giriş noktasında bekleme (Uzun tutuldu, skill ile kısalır)
        float waitDur = baseEntryWaitDuration / speedMult;
        if (waitDur > 0.001f)
        {
            yield return new WaitForSeconds(waitDur);
        }

        // 3. Hazneye çekilme
        elapsed = 0f;
        float suckDur = baseSuckDuration / speedMult;
        while (elapsed < suckDur)
        {
            if (laundry == null) yield break;
            elapsed += Time.deltaTime;
            float t = elapsed / suckDur;
            tr.position = Vector3.Lerp(inPos, chamberPos, t);
            tr.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 0.25f, t);
            yield return null;
        }

        int cash = laundry.ItemData != null ? laundry.ItemData.cashValue : 12;
        _accumulatedCash += cash;
        _totalIronScore += laundry.IronQualityScore;
        _currentBatchCount++;
        UpdateCounterUI();

        if (dropSfx != null) dropSfx.Play();

        if (LaundryPool.Instance != null)
            LaundryPool.Instance.Despawn(laundry.gameObject);
        else
            Destroy(laundry.gameObject);

        // 4. KONTROL: Eğer oda açıksa ve 25'e ulaştıysa paketlemeyi başlat
        // Oda kilitliyse çamaşırlar haznede beklemeye devam eder.
        if (_isRoomUnlocked && _currentBatchCount >= requiredClothesPerBox && !_isDispensing)
        {
            StartCoroutine(DispenseBoxRoutine());
        }
    }

  private IEnumerator DispenseBoxRoutine()
    {
        _isDispensing = true;

        // 1. KONTROL: Prefab atanmış mı?
        if (boxPrefab == null)
        {
            Debug.LogError("<color=red>[PackagingMachine]</color> Box Prefab slotu Inspector'da BOŞ! Kutu spawn edilemiyor.");
            _isDispensing = false;
            yield break;
        }

        // 2. PALET KONTROLÜ: Palet varsa ve doluysa bekle
        float waitTimeout = 0f;
        while (PalletZone.Instance != null && PalletZone.Instance.IsFull)
        {
            waitTimeout += 0.2f;
            if (waitTimeout > 30f) break; // Sonsuz kilitlenmeyi önler
            yield return new WaitForSeconds(0.2f);
        }

        int targetSlot = -1;
        Vector3 chamberPos = packingChamberPoint != null ? packingChamberPoint.position : transform.position;
        Vector3 dropPos = beltDropPoint != null ? beltDropPoint.position : chamberPos + Vector3.down * 0.8f;
        Vector3 exitPos = conveyorExitPoint != null ? conveyorExitPoint.position : dropPos + Vector3.right * 2.2f;
        Vector3 slotTargetPos = exitPos + Vector3.right * 0.8f; // Fallback hedefi

        // Palet varsa slot al, yoksa doğrudan çıkışa bırak
        if (PalletZone.Instance != null)
        {
            if (!PalletZone.Instance.TryGetNextAvailableSlot(out targetSlot, out var foundPos))
            {
                // Slot bulunamazsa bile akışı tıkama, yedek konuma at
                slotTargetPos = exitPos;
            }
            else
            {
                slotTargetPos = foundPos;
            }
        }

        float speedMult = GetSpeedMultiplier();
        float pressDur = basePressDuration / speedMult;
        yield return new WaitForSeconds(pressDur);

        if (packSteamPS != null) packSteamPS.Play();
        if (packAudio != null) packAudio.Play();

        // Kutu Üretimi
        GameObject boxObj = Instantiate(boxPrefab, chamberPos, Quaternion.identity);
        if (boxObj.TryGetComponent<PackedBox>(out var box))
        {
            int avgQuality = Mathf.RoundToInt((float)_totalIronScore / Mathf.Max(1, requiredClothesPerBox));
            box.LaunchToPallet(_accumulatedCash, avgQuality, dropPos, exitPos, targetSlot, slotTargetPos);
        }
        else
        {
            Debug.LogError("<color=red>[PackagingMachine]</color> Box Prefab üzerinde PackedBox.cs scripti bulunamadı!");
        }

        // Sayaçları ve kilidi sıfırla
        _currentBatchCount = 0;
        _accumulatedCash = 0;
        _totalIronScore = 0;
        UpdateCounterUI();

        yield return new WaitForSeconds(0.1f / speedMult);
        _isDispensing = false; // Kilidi kesin olarak kaldır
    }

    private void UpdateCounterUI()
    {
        if (counterText != null)
        {
            if (!_isRoomUnlocked)
            {
                counterText.text = $"{_currentBatchCount} (LOCKED)";
            }
            else
            {
                counterText.text = $"{_currentBatchCount}/{requiredClothesPerBox}";
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        if (entryPoint != null) Gizmos.DrawWireSphere(entryPoint.position, 0.18f);

        Gizmos.color = Color.yellow;
        if (packingChamberPoint != null) Gizmos.DrawWireCube(packingChamberPoint.position, new Vector3(0.35f, 0.35f, 0.1f));

        Gizmos.color = Color.magenta;
        if (beltDropPoint != null) Gizmos.DrawWireSphere(beltDropPoint.position, 0.18f);

        Gizmos.color = Color.green;
        if (conveyorExitPoint != null) Gizmos.DrawWireSphere(conveyorExitPoint.position, 0.18f);
    }
}