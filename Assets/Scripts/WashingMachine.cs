using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class WashingMachine : MonoBehaviour
{
    [Header("Makine Ayarları")]
    [SerializeField] private int baseLaundryCapacity = 10;
    [SerializeField] private float baseWashDuration = 5.0f;
    [SerializeField] private Transform machineTarget;

    [Header("Juice & Popups")]
    [Tooltip("Outline/Glow ayarlı TextMeshPro içeren FloatingText Prefab'i")]
    [SerializeField] private GameObject floatingPopupPrefab;

    [Header("Görsel & UI")]
    [SerializeField] private TextMeshPro countText;
    [SerializeField] private SpriteRenderer machineRenderer;
    [SerializeField] private SpriteRenderer doorRenderer;

    [Header("Sprite Tabanlı Animasyon")]
    [SerializeField] private Sprite idleSprite;
    [SerializeField] private Sprite[] washSprites;
    [SerializeField] private float frameRate = 0.1f;

    [Header("Juice & Animation Settings")]
    [Tooltip("Efektin uygulanacağı transform (boş bırakılırsa bu objeyi kullanır)")]
    [SerializeField] private Transform visualTransform;
    [SerializeField] private float dropSquashAmount = 0.14f;
    [SerializeField] private float washShakeMagnitude = 0.06f;

    [Header("Efekt Görselleri (Köpük)")]
    [SerializeField] private Sprite[] foamSprites;
    [SerializeField] private float foamSpawnInterval = 0.25f;

    [Header("Tamir İkonu")]
    [SerializeField] private GameObject repairIconObject;

    private int _currentLaundryCount = 0;
    private int _reservedLaundryCount = 0;
    private bool _isWashing = false;
    private bool _isBroken = false;

    private float _totalAccumulatedDirtiness = 0f;

    private Vector3 _originalVisualScale;
    private Vector3 _originalVisualPos;

    private Coroutine _washCoroutine;
    private Coroutine _iconBobbingCoroutine;
    private Coroutine _juiceBounceCoroutine;

    private readonly List<LaundryItemData> _containedItems = new List<LaundryItemData>();

    public int MaxLaundryCapacity
    {
        get
        {
            int extraCapacity = 0;
            if (SkillTreeManager.Instance != null)
            {
                extraCapacity = Mathf.RoundToInt(SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.MachineCapacity));
            }
            return baseLaundryCapacity + extraCapacity;
        }
    }

    public Transform MachineTarget => machineTarget != null ? machineTarget : transform;
    public int CurrentLaundryCount => _currentLaundryCount;
    public bool IsWashing => _isWashing;
    public bool IsBroken => _isBroken;

    public bool CanAcceptLaundry => gameObject.activeInHierarchy && !_isWashing && !_isBroken && _currentLaundryCount < MaxLaundryCapacity;
    public bool IsMachineFull => !gameObject.activeInHierarchy || _isWashing || _isBroken || _currentLaundryCount >= MaxLaundryCapacity;

    private bool IsAutoWashUnlocked()
    {
        if (SkillTreeManager.Instance == null) return false;
        return SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.AutoWash) > 0;
    }

    private void Awake()
    {
        if (machineTarget == null) machineTarget = transform;
        if (machineRenderer == null) machineRenderer = GetComponent<SpriteRenderer>();
        if (idleSprite == null && machineRenderer != null) idleSprite = machineRenderer.sprite;

        if (visualTransform == null) visualTransform = transform;
        _originalVisualScale = visualTransform.localScale;
        _originalVisualPos = visualTransform.localPosition;
    }

    private void Start()
    {
        if (doorRenderer != null) doorRenderer.enabled = true;
        if (repairIconObject != null) repairIconObject.SetActive(false);

        if (MachineBreakdownManager.Instance != null)
        {
            MachineBreakdownManager.Instance.RegisterMachine(this);
        }

        UpdateDisplay();
    }

    private void OnEnable()
    {
        GoldenLaundryManager.OnFrenzyStarted += HandleFrenzyStarted;
    }

    private void OnDisable()
    {
        _reservedLaundryCount = 0;
        ResetVisualTransforms();
        GoldenLaundryManager.OnFrenzyStarted -= HandleFrenzyStarted;
    }

    private void HandleFrenzyStarted()
    {
        if (!_isWashing && _currentLaundryCount > 0 && !_isBroken)
        {
            StartWashCycle();
        }
    }

    private void OnDestroy()
    {
        if (MachineBreakdownManager.Instance != null)
        {
            MachineBreakdownManager.Instance.UnregisterMachine(this);
        }
    }

    private void ResetVisualTransforms()
    {
        if (visualTransform != null)
        {
            visualTransform.localScale = _originalVisualScale;
            visualTransform.localPosition = _originalVisualPos;
            visualTransform.localRotation = Quaternion.identity;
        }
    }

    #region Arıza & Tamir

    public void SetBrokenState(bool broken)
    {
        _isBroken = broken;

        if (_isBroken)
        {
            _reservedLaundryCount = 0;
            if (repairIconObject != null)
            {
                repairIconObject.SetActive(true);
                if (_iconBobbingCoroutine != null) StopCoroutine(_iconBobbingCoroutine);
                _iconBobbingCoroutine = StartCoroutine(RepairIconBobbingRoutine());
            }
        }
        else
        {
            if (repairIconObject != null) repairIconObject.SetActive(false);

            if (_iconBobbingCoroutine != null)
            {
                StopCoroutine(_iconBobbingCoroutine);
                _iconBobbingCoroutine = null;
            }

            if (MachineBreakdownManager.Instance != null)
            {
                MachineBreakdownManager.Instance.NotifyMachineRepaired(this);
            }
        }

        UpdateDisplay();
    }

    public void Repair()
    {
        if (!_isBroken) return;
        SetBrokenState(false);
    }

    private IEnumerator RepairIconBobbingRoutine()
    {
        if (repairIconObject == null) yield break;

        Vector3 initialPos = repairIconObject.transform.localPosition;
        float bobSpeed = 4f;
        float bobHeight = 0.15f;

        while (_isBroken)
        {
            float newY = initialPos.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            repairIconObject.transform.localPosition = new Vector3(initialPos.x, newY, initialPos.z);
            yield return null;
        }

        repairIconObject.transform.localPosition = initialPos;
    }

    #endregion

    #region Çamaşır Ekleme & Rezervasyon

    public bool TryReserveMachineSlot()
    {
        if (!CanAcceptLaundry) return false;
        if ((_currentLaundryCount + _reservedLaundryCount) >= MaxLaundryCapacity) return false;

        _reservedLaundryCount++;
        return true;
    }

    public void ReleaseReservedSlot()
    {
        if (_reservedLaundryCount > 0) _reservedLaundryCount--;
    }

    public bool TryAddLaundry(int cashValue, float dirtinessValue = 2f)
    {
        return TryAddLaundry(null, cashValue, dirtinessValue, null);
    }

    public bool TryAddLaundry(LaundryData data, int cashValue, float dirtinessValue = 2f)
    {
        return TryAddLaundry(data, cashValue, dirtinessValue, null);
    }

    public bool TryAddLaundry(LaundryData data, int cashValue, float dirtinessValue, GameObject physicalInstance)
    {
        if (_reservedLaundryCount > 0) _reservedLaundryCount--;

        int cap = MaxLaundryCapacity;

        if (_currentLaundryCount >= cap || _isWashing || _isBroken || !gameObject.activeInHierarchy)
            return false;

        _currentLaundryCount++;
        _totalAccumulatedDirtiness += dirtinessValue;

        bool isGoldenFrenzy = GoldenLaundryManager.Instance != null && GoldenLaundryManager.Instance.IsFrenzyActive;

        if (physicalInstance != null)
        {
            physicalInstance.SetActive(false);
        }

        _containedItems.Add(new LaundryItemData(data, cashValue, dirtinessValue, isGoldenFrenzy, physicalInstance));

        UpdateDisplay();
        TriggerItemDropJuice();

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayMachineLoadSound();
        }

        if (_currentLaundryCount >= cap)
        {
            _reservedLaundryCount = 0;
            if (IsAutoWashUnlocked())
            {
                StartWashCycle();
            }
            else
            {
                if (countText != null) countText.text = "<color=yellow>READY!</color>";
            }
        }

        return true;
    }

    private void TriggerItemDropJuice()
    {
        if (_isWashing || visualTransform == null) return;
        if (_juiceBounceCoroutine != null) StopCoroutine(_juiceBounceCoroutine);
        _juiceBounceCoroutine = StartCoroutine(ItemDropJuiceRoutine());
    }

    private IEnumerator ItemDropJuiceRoutine()
    {
        float duration = 0.16f;
        float elapsed = 0f;
        float half = duration * 0.5f;

        Vector3 squashed = new Vector3(
            _originalVisualScale.x * (1f + dropSquashAmount),
            _originalVisualScale.y * (1f - dropSquashAmount),
            _originalVisualScale.z
        );

        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            visualTransform.localScale = Vector3.Lerp(_originalVisualScale, squashed, elapsed / half);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            visualTransform.localScale = Vector3.Lerp(squashed, _originalVisualScale, elapsed / half);
            yield return null;
        }

        visualTransform.localScale = _originalVisualScale;
        _juiceBounceCoroutine = null;
    }

    #endregion

    #region Yıkama Süreci

    public void StartWashCycle()
    {
        if (_isWashing || _currentLaundryCount <= 0 || _isBroken) return;

        _reservedLaundryCount = 0;

        if (_juiceBounceCoroutine != null)
        {
            StopCoroutine(_juiceBounceCoroutine);
            _juiceBounceCoroutine = null;
        }

        if (_washCoroutine != null) StopCoroutine(_washCoroutine);
        _washCoroutine = StartCoroutine(WashCycleRoutine());
    }

    public bool ForceStartWash()
    {
        if (_currentLaundryCount <= 0) return false;

        if (_washCoroutine != null) StopCoroutine(_washCoroutine);

        ShowInstantWashPopup();
        CompleteWash();
        return true;
    }

    private IEnumerator WashCycleRoutine()
    {
        _isWashing = true;

        if (doorRenderer != null) doorRenderer.enabled = false;

        float speedBonus = SkillTreeManager.Instance != null 
            ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.MachineSpeed) 
            : 0f;

        bool isFrenzyAtStart = GoldenLaundryManager.Instance != null && GoldenLaundryManager.Instance.IsFrenzyActive;
        float calculatedDuration = Mathf.Max(0.2f, baseWashDuration / (1f + Mathf.Max(0f, speedBonus)));
        float finalDuration = isFrenzyAtStart ? 0.05f : calculatedDuration;

        float elapsed = 0f;
        int frameIndex = 0;
        float frameTimer = 0f;
        float foamTimer = 0f;

        while (elapsed < finalDuration)
        {
            if (GoldenLaundryManager.Instance != null && GoldenLaundryManager.Instance.IsFrenzyActive)
            {
                break;
            }

            if (!_isBroken)
            {
                elapsed += Time.deltaTime;
                frameTimer += Time.deltaTime;
                foamTimer += Time.deltaTime;

                if (countText != null)
                {
                    float remainingTime = Mathf.Max(0f, finalDuration - elapsed);
                    countText.text = $"{remainingTime:F1}s";
                }

                if (washSprites != null && washSprites.Length > 0 && frameTimer >= frameRate)
                {
                    frameTimer = 0f;
                    frameIndex = (frameIndex + 1) % washSprites.Length;
                    if (machineRenderer != null && washSprites[frameIndex] != null)
                    {
                        machineRenderer.sprite = washSprites[frameIndex];
                    }
                }

                if (foamSprites != null && foamSprites.Length > 0 && foamTimer >= foamSpawnInterval)
                {
                    foamTimer = 0f;
                    SpawnWashingFoam();
                }

                if (visualTransform != null)
                {
                    float xShake = Random.Range(-washShakeMagnitude, washShakeMagnitude);
                    float yShake = Random.Range(-washShakeMagnitude * 0.5f, washShakeMagnitude * 0.5f);
                    visualTransform.localPosition = _originalVisualPos + new Vector3(xShake, yShake, 0f);

                    float zRot = Random.Range(-1.5f, 1.5f);
                    visualTransform.localRotation = Quaternion.Euler(0f, 0f, zRot);
                }
            }

            yield return null;
        }

        CompleteWash();
    }

    private void SpawnWashingFoam()
    {
        if (foamSprites == null || foamSprites.Length == 0) return;
        Sprite selectedFoam = foamSprites[Random.Range(0, foamSprites.Length)];
        if (selectedFoam == null) return;

        GameObject foamObj = new GameObject("WashingFoam_FX");

        float angleDeg = Random.Range(15f, 165f);
        float angleRad = angleDeg * Mathf.Deg2Rad;
        Vector2 launchDir = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad)).normalized;

        float spawnRadiusX = Random.Range(0.2f, 1.25f) * (launchDir.x < 0 ? -1f : 1f);
        float spawnRadiusY = Random.Range(-0.2f, 0.9f);
        Vector3 spawnOffset = new Vector3(spawnRadiusX, spawnRadiusY, 0f);
        foamObj.transform.position = transform.position + spawnOffset;

        FloatingFoamSprite foam = foamObj.AddComponent<FloatingFoamSprite>();

        float randomLife = Random.Range(4.5f, 7.5f);
        float randomSpeed = Random.Range(0.45f, 0.9f);
        float randomScale = Random.Range(0.65f, 1.35f);

        foam.Setup(selectedFoam, launchDir, speed: randomSpeed, lifeTime: randomLife, scale: randomScale, sortingLayer: "Fx", sortingOrder: 950);
    }

    private void CompleteWash()
    {
        _isWashing = false;
        _reservedLaundryCount = 0;
        ResetVisualTransforms();

        if (doorRenderer != null) doorRenderer.enabled = true;
        if (machineRenderer != null && idleSprite != null) machineRenderer.sprite = idleSprite;

        // 1. Deterjan ödülü (Kirlilik seviyesine göre her zaman verilir)
        float extractMultiplier = SkillTreeManager.Instance != null 
            ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.DetergentPerDirtiness) 
            : 0f;

        float frenzyMultiplier = GoldenLaundryManager.Instance != null 
            ? GoldenLaundryManager.Instance.FrenzyCashMultiplier 
            : 1f;

        int earnedDetergent = Mathf.RoundToInt((_totalAccumulatedDirtiness * (1f + extractMultiplier)) * frenzyMultiplier);
        earnedDetergent = Mathf.Max(1, earnedDetergent);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddDetergent(earnedDetergent);

            for (int i = 0; i < _currentLaundryCount; i++)
            {
                GameManager.Instance.RegisterWashedLaundryStats();
            }
        }

        ShowDetergentPopup(earnedDetergent);

        // 2. ODA KİLİDİ VE TRANSFER KONTROLÜ
        bool isDryerRoomUnlocked = false;
        if (FanManager.Instance != null && FanManager.Instance.IsDryerRoomUnlocked)
        {
            isDryerRoomUnlocked = true;
        }
        else if (CatapultManager.Instance != null && CatapultManager.Instance.IsRoomUnlocked)
        {
            isDryerRoomUnlocked = true;
        }

        if (_containedItems.Count > 0)
        {
            float cashMultiplier = SkillTreeManager.Instance != null 
                ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.IncomeMultiplier) 
                : 0f;

            // DURUM A: Kurutma odası henüz kilitli -> Doğrudan nakit parayı ver.
            if (!isDryerRoomUnlocked)
            {
                int totalCashFromWash = 0;
                
                for (int i = 0; i < _containedItems.Count; i++)
                {
                    totalCashFromWash += _containedItems[i].baseCashValue;
                    if (_containedItems[i].physicalObject != null)
                    {
                        if (LaundryPool.Instance != null) LaundryPool.Instance.Despawn(_containedItems[i].physicalObject);
                        else Destroy(_containedItems[i].physicalObject);
                    }
                }

                int finalCashReward = Mathf.RoundToInt(totalCashFromWash * (1f + cashMultiplier) * frenzyMultiplier);

                if (GameManager.Instance != null) GameManager.Instance.AddCashOnly(finalCashReward);
                ShowCashPopup(finalCashReward);
            }
            // DURUM B: 2. Oda açık -> Çamaşırları transfer makinesine aktar (BONUSLARI İÇİNE YAZARAK)
            else
            {
                if (TryGetComponent<ModularPipeBulge>(out var localPipe))
                {
                    localPipe.TriggerBulge();
                }

                List<LaundryItemData> itemsToSend = new List<LaundryItemData>(_containedItems);

                // BUG FIX: Gelir çarpanlarını (Income & Frenzy) diğer odalara aktarılacak eşyalara önceden işle!
                // Böylece Paketleme ve Kargo arabası bu eşyayı koliye basarken gerçek (çarpanlı) değerini alır.
                for (int i = 0; i < itemsToSend.Count; i++)
                {
                    float baseValue = itemsToSend[i].baseCashValue;
                    itemsToSend[i].baseCashValue = Mathf.RoundToInt(baseValue * (1f + cashMultiplier) * frenzyMultiplier);
                }

                if (TransferMachineManager.Instance != null)
                {
                    TransferMachineManager.Instance.DistributeFromWasher(transform.position, itemsToSend);
                }
                else
                {
                    WallTransferMachine singleMachine = FindFirstObjectByType<WallTransferMachine>();
                    if (singleMachine != null)
                    {
                        singleMachine.ReceiveFromWashers(itemsToSend);
                    }
                    else if (CatapultManager.Instance != null)
                    {
                        for (int i = 0; i < itemsToSend.Count; i++)
                        {
                            CatapultManager.Instance.EnqueueLaundryForLaunch(itemsToSend[i]);
                        }
                    }
                }
            }
        }

        _containedItems.Clear();
        _currentLaundryCount = 0;
        _totalAccumulatedDirtiness = 0f;
        _washCoroutine = null;

        UpdateDisplay();
    }

    private void ShowCashPopup(int cashAmount)
    {
        if (floatingPopupPrefab != null)
        {
            Vector3 spawnPos = transform.position + new Vector3(0f, 1.1f, 0f);
            GameObject textObj = Instantiate(floatingPopupPrefab, spawnPos, Quaternion.identity);

            if (textObj.TryGetComponent<FloatingText>(out FloatingText ft))
            {
                Color cashColor = new Color(0.2f, 1f, 0.2f, 1f);
                ft.Setup($"+${cashAmount}", cashColor);
            }
        }
    }

    private void ShowDetergentPopup(int detergentAmount)
    {
        if (floatingPopupPrefab != null)
        {
            Vector3 spawnPos = transform.position + new Vector3(0f, 0.7f, 0f);
            GameObject textObj = Instantiate(floatingPopupPrefab, spawnPos, Quaternion.identity);

            if (textObj.TryGetComponent<FloatingText>(out FloatingText ft))
            {
                Color detergentColor = new Color(0.25f, 0.85f, 1f, 1f);
                ft.Setup($"+{detergentAmount} Detergent", detergentColor);
            }
        }
    }

    private void ShowInstantWashPopup()
    {
        if (floatingPopupPrefab != null)
        {
            Vector3 spawnPos = transform.position + new Vector3(0f, 1.1f, 0f);
            GameObject textObj = Instantiate(floatingPopupPrefab, spawnPos, Quaternion.identity);

            if (textObj.TryGetComponent<FloatingText>(out FloatingText ft))
            {
                Color instantColor = new Color(0.4f, 1f, 0.9f, 1f);
                ft.Setup("INSTANT WASH!", instantColor);
            }
        }
    }

    public void UpdateDisplay()
    {
        if (countText != null)
        {
            int cap = MaxLaundryCapacity;

            if (_isBroken)
            {
                countText.text = "<color=red>BROKEN</color>";
            }
            else if (!_isWashing)
            {
                if (_currentLaundryCount >= cap && !IsAutoWashUnlocked())
                {
                    countText.text = "<color=yellow>READY!</color>";
                }
                else
                {
                    countText.text = $"{_currentLaundryCount}/{cap}";
                }
            }
        }
    }

    public bool TryManualStartWash()
    {
        if (_isWashing || _isBroken || _currentLaundryCount <= 0)
            return false;

        StartWashCycle();
        return true;
    }

    #endregion
}