using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class PackagingMachine : MonoBehaviour
{
    public static PackagingMachine Instance { get; private set; }
    public static readonly List<PackagingMachine> AllMachines = new List<PackagingMachine>();

    [Header("Kilit / Oda Durumu")]
    [SerializeField] private bool isUnlockedByDefault = false;
    private bool _isRoomUnlocked = false;
    public bool IsRoomUnlocked => _isRoomUnlocked;

    [Header("Bağlı Konveyör Bandı & Hedef Palet")]
    [Tooltip("Bu makine açıldığında birlikte aktif olacak konveyör bandı")]
    [SerializeField] private ConveyorBeltMachine linkedBelt;
    [Tooltip("Bu makinenin kutuları dizeceği palet. Boş bırakılırsa kendi altındaki veya en yakın müsait paleti otomatik seçer.")]
    [SerializeField] private PalletZone targetPallet;
    public ConveyorBeltMachine LinkedBelt => linkedBelt;
    public PalletZone TargetPallet => targetPallet;

    [Header("Paketleme & Tampon Kapasitesi")]
    [SerializeField] private int requiredClothesPerBox = 25;
    [Tooltip("İçeride maksimum kaç çamaşır birikebilir? Doluysa yeni çamaşır kabul etmez.")]
    [SerializeField] private int maxBufferCapacity = 50;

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
    private int _incomingInFlightCount = 0;
    private int _accumulatedCash = 0;
    private int _totalIronScore = 0;
    private bool _isDispensing = false;

    private float _frameTimer = 0f;
    private int _currentFrameIdx = 0;

    public Transform EntryPoint => entryPoint != null ? entryPoint : transform;

    private PalletZone ResolveTargetPallet()
    {
        if (targetPallet != null) return targetPallet;

        Vector3 searchOrigin = conveyorExitPoint != null ? conveyorExitPoint.position : transform.position;
        PalletZone closest = PalletZone.GetClosestAvailablePallet(searchOrigin);
        if (closest != null) return closest;

        if (PalletZone.AllPallets.Count > 0)
        {
            PalletZone best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < PalletZone.AllPallets.Count; i++)
            {
                PalletZone p = PalletZone.AllPallets[i];
                if (p == null || !p.gameObject.activeInHierarchy) continue;
                float sqr = ((Vector2)p.transform.position - (Vector2)searchOrigin).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = p;
                }
            }
            if (best != null) return best;
        }

        return PalletZone.Instance;
    }

    public bool CanAcceptLaundry
    {
        get
        {
            if (!_isRoomUnlocked) return false;

            PalletZone pallet = ResolveTargetPallet();
            if (pallet != null && pallet.IsFull && (_currentBatchCount + _incomingInFlightCount) >= requiredClothesPerBox)
                return false;

            return (_currentBatchCount + _incomingInFlightCount) < maxBufferCapacity;
        }
    }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        if (!AllMachines.Contains(this)) AllMachines.Add(this);

        if (machineRenderer == null) machineRenderer = GetComponent<SpriteRenderer>();
        if (linkedBelt == null) linkedBelt = GetComponentInChildren<ConveyorBeltMachine>(true);
        if (targetPallet == null) targetPallet = GetComponentInChildren<PalletZone>(true);
    }

    private void OnDestroy()
    {
        AllMachines.Remove(this);
        if (Instance == this)
            Instance = AllMachines.Count > 0 ? AllMachines[0] : null;
    }

    private void Start()
    {
        if (isUnlockedByDefault && !_isRoomUnlocked)
        {
            SetRoomUnlocked(true);
        }
        UpdateCounterUI();
    }

    public void SetRoomUnlocked(bool unlocked)
    {
        _isRoomUnlocked = unlocked;
        gameObject.SetActive(unlocked);

        if (linkedBelt != null)
        {
            linkedBelt.gameObject.SetActive(unlocked);
            linkedBelt.SetUnlocked(unlocked);
        }

        if (targetPallet != null)
        {
            targetPallet.gameObject.SetActive(unlocked);
        }

        UpdateCounterUI();

        if (_isRoomUnlocked && _currentBatchCount >= requiredClothesPerBox && !_isDispensing)
        {
            StartCoroutine(DispenseBoxRoutine());
        }
    }

    public static PackagingMachine GetAvailableMachine()
    {
        for (int i = 0; i < AllMachines.Count; i++)
        {
            PackagingMachine m = AllMachines[i];
            if (m != null && m.gameObject.activeInHierarchy && m.CanAcceptLaundry)
            {
                return m;
            }
        }
        return null;
    }

    public static Transform GetAutoFlyTarget(out PackagingMachine targetMachine)
    {
        targetMachine = GetAvailableMachine();
        if (targetMachine == null) return null;

        if (targetMachine.linkedBelt != null && targetMachine.linkedBelt.IsUnlocked)
            return targetMachine.linkedBelt.EntryPoint;

        return targetMachine.EntryPoint;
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
        if (!_isRoomUnlocked) return;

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

    public bool TryReceiveLaundry(LaundryBomb laundry)
    {
        if (laundry == null || !CanAcceptLaundry) return false;
        ReceiveLaundryFromBelt(laundry);
        return true;
    }

    public void ReceiveLaundryFromBelt(LaundryBomb laundry)
    {
        if (laundry == null) return;
        _incomingInFlightCount++;
        StartCoroutine(ProcessIncomingLaundry(laundry));
    }

    private IEnumerator ProcessIncomingLaundry(LaundryBomb laundry)
    {
        float speedMult = GetSpeedMultiplier();
        Transform tr = laundry.transform;
        Vector3 startPos = tr.position;
        Vector3 inPos = entryPoint != null ? entryPoint.position : transform.position + Vector3.up;
        Vector3 chamberPos = packingChamberPoint != null ? packingChamberPoint.position : transform.position;

        float elapsed = 0f;
        float dropDuration = 0.25f / speedMult;
        while (elapsed < dropDuration)
        {
            if (laundry == null)
            {
                _incomingInFlightCount = Mathf.Max(0, _incomingInFlightCount - 1);
                yield break;
            }
            elapsed += Time.deltaTime;
            float t = elapsed / dropDuration;
            Vector3 linear = Vector3.Lerp(startPos, inPos, t);
            float arc = Mathf.Sin(t * Mathf.PI) * 0.25f;
            tr.position = new Vector3(linear.x, linear.y + arc, linear.z);
            yield return null;
        }

        if (laundry == null)
        {
            _incomingInFlightCount = Mathf.Max(0, _incomingInFlightCount - 1);
            yield break;
        }

        tr.position = inPos;

        float waitDur = baseEntryWaitDuration / speedMult;
        if (waitDur > 0.001f)
        {
            yield return new WaitForSeconds(waitDur);
        }

        elapsed = 0f;
        float suckDur = baseSuckDuration / speedMult;
        while (elapsed < suckDur)
        {
            if (laundry == null)
            {
                _incomingInFlightCount = Mathf.Max(0, _incomingInFlightCount - 1);
                yield break;
            }
            elapsed += Time.deltaTime;
            float t = elapsed / suckDur;
            tr.position = Vector3.Lerp(inPos, chamberPos, t);
            tr.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 0.25f, t);
            yield return null;
        }

        _incomingInFlightCount = Mathf.Max(0, _incomingInFlightCount - 1);

        if (laundry != null)
        {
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
        }

        if (_isRoomUnlocked && _currentBatchCount >= requiredClothesPerBox && !_isDispensing)
        {
            StartCoroutine(DispenseBoxRoutine());
        }
    }

    private IEnumerator DispenseBoxRoutine()
    {
        _isDispensing = true;

        if (boxPrefab == null)
        {
            Debug.LogError("<color=red>[PackagingMachine]</color> Box Prefab slotu Inspector'da BOŞ! Kutu spawn edilemiyor.");
            _isDispensing = false;
            yield break;
        }

        PalletZone activePallet = ResolveTargetPallet();
        float waitTimeout = 0f;
        while (activePallet != null && activePallet.IsFull)
        {
            waitTimeout += 0.2f;
            if (waitTimeout > 30f) break;
            yield return new WaitForSeconds(0.2f);
            activePallet = ResolveTargetPallet();
        }

        int targetSlot = -1;
        Vector3 chamberPos = packingChamberPoint != null ? packingChamberPoint.position : transform.position;
        Vector3 dropPos = beltDropPoint != null ? beltDropPoint.position : chamberPos + Vector3.down * 0.8f;
        Vector3 exitPos = conveyorExitPoint != null ? conveyorExitPoint.position : dropPos + Vector3.right * 2.2f;
        Vector3 slotTargetPos = exitPos + Vector3.right * 0.8f;

        if (activePallet != null)
        {
            if (!activePallet.TryGetNextAvailableSlot(out targetSlot, out var foundPos))
                slotTargetPos = exitPos;
            else
                slotTargetPos = foundPos;
        }

        float speedMult = GetSpeedMultiplier();
        float pressDur = basePressDuration / speedMult;
        yield return new WaitForSeconds(pressDur);

        if (packSteamPS != null) packSteamPS.Play();
        if (packAudio != null) packAudio.Play();

        int clothesUsed = Mathf.Min(_currentBatchCount, requiredClothesPerBox);
        float batchRatio = (float)clothesUsed / Mathf.Max(1, _currentBatchCount);
        int boxCash = Mathf.RoundToInt(_accumulatedCash * batchRatio);
        int boxScore = Mathf.RoundToInt(_totalIronScore * batchRatio);

        GameObject boxObj = Instantiate(boxPrefab, chamberPos, Quaternion.identity);

        // Görev sistemi: 1 koli üretildi
        if (QuestManager.Instance != null)
        {
            QuestManager.Instance.NotifyProgress(QuestObjectiveType.PackBoxes, 1);
        }
        if (boxObj.TryGetComponent<PackedBox>(out var box))
        {
            int avgQuality = Mathf.RoundToInt((float)boxScore / Mathf.Max(1, clothesUsed));
            box.LaunchToPallet(boxCash, avgQuality, dropPos, exitPos, targetSlot, slotTargetPos, activePallet);
        }

        _currentBatchCount = Mathf.Max(0, _currentBatchCount - clothesUsed);
        _accumulatedCash = Mathf.Max(0, _accumulatedCash - boxCash);
        _totalIronScore = Mathf.Max(0, _totalIronScore - boxScore);
        UpdateCounterUI();

        yield return new WaitForSeconds(0.1f / speedMult);
        _isDispensing = false;

        if (_isRoomUnlocked && _currentBatchCount >= requiredClothesPerBox)
        {
            StartCoroutine(DispenseBoxRoutine());
        }
    }

    private void UpdateCounterUI()
    {
        if (counterText != null)
        {
            if (!_isRoomUnlocked)
                counterText.text = $"{_currentBatchCount} (LOCKED)";
            else if (!CanAcceptLaundry)
                counterText.text = $"{_currentBatchCount}/{requiredClothesPerBox} (FULL)";
            else
                counterText.text = $"{_currentBatchCount}/{requiredClothesPerBox}";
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

        if (targetPallet != null)
        {
            Gizmos.color = Color.white;
            Gizmos.DrawLine(transform.position, targetPallet.transform.position);
        }
    }
}