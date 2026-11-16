using System.Collections;
using UnityEngine;

public class LaundryBomb : MonoBehaviour
{
    public enum LaundryState { Dirty, Wet, Clean }
    public static event System.Action OnAnyLaundryDried;
    
    [Header("Durum (Otomatik Atanır)")]
    public LaundryState currentState = LaundryState.Dirty;

    public LaundryData ItemData => _myInventoryData;

    [Header("Görsel Durumlar (Sprites)")]
    [Tooltip("Kirli hali (Boş bırakılırsa orijinalini kullanır)")]
    [SerializeField] private Sprite dirtySprite;
    [Tooltip("Yıkanmış Islak hali")]
    [SerializeField] private Sprite wetSprite;
    [Tooltip("Kurumuş Temiz hali")]
    [SerializeField] private Sprite drySprite;

    [Header("Kurutma Ayarları")]
    public float maxWetness = 100f;
    private float _currentWetness;

    [Header("Ütü Kalite Puanı (Teslimat Odası İçin)")]
    [SerializeField] private int ironQualityScore = 0;
    public int IronQualityScore => ironQualityScore;

    [Header("Juice & Popups")]
    [SerializeField] private GameObject floatingPopupPrefab;

    [Header("Hedefe Uçuş Hızı")]
    [SerializeField] private float flyToTargetSpeed = 10f;

    [Header("Ekonomi Dengesi")]
    [Tooltip("Yerden toplandığında temel değerin yüzde kaçı kadar anlık para versin")]
    [Range(0.05f, 1f)]
    [SerializeField] private float groundCollectCashRatio = 0.15f;

    [Header("Debug")]
    [Tooltip("Açıksa bant seçerken Console'a her bandın durumunu yazar")]
    [SerializeField] private bool debugBeltSelection = false;

    private Transform _machineTarget;
    private Vector3 _startPos;
    private Vector3 _targetPos;
    
    private float _throwDuration = 0.8f;
    private float _arcHeight = 2.5f;
    private float _flySpeed = 12f;
    
    private float _timer = 0f;
    private bool _isLanding = false;
    private bool _isCollected = false;
    private bool _isFlyingToDryerTarget = false;
    private bool _isFlyingToBelt = false;

    private LaundryData _myInventoryData;
    private SpriteRenderer _spriteRenderer;
    private Collider2D _myCollider;
    private Rigidbody2D _myRb;

    private bool _isJumpingUp = false;      
    private float _jumpTimer = 0f;
    private float _jumpDuration = 0.2f;    
    private float _jumpForce = 2.5f;        
    private float _rotationSpeed;           
    private Vector3 _jumpStartPos;
    private Vector3 _originalScale = Vector3.one;

    private bool _isBasketDump = false;
    private bool _isHeadingToMachine = false;
    private WashingMachine _reservedMachine;
    private Transform _assignedTargetTransform;

    private Coroutine _decayCoroutine;
    private Coroutine _flightCoroutine;
    [SerializeField] private float BASE_GROUND_WAIT_DURATION = 8.5f;
    private const float FADE_OUT_DURATION = 1.2f;

    private float _currentDirtiness = 2f; 
    private float _groundDropTime = 0f;

    private static GameManagerUI _cachedUI;
    private static float _nextUISearchTime;
    private static float _cachedFlyBonus;
    private static float _flyBonusFetchTime = -10f;
    private static WaitForSeconds _groundWait;
    private static float _groundWaitValue = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _cachedUI = null;
        _nextUISearchTime = 0f;
        _cachedFlyBonus = 0f;
        _flyBonusFetchTime = -10f;
        _groundWait = null;
        _groundWaitValue = -1f;
    }

    private static float GetFlySpeedBonus()
    {
        if (SkillTreeManager.Instance == null) return 0f;

        if (Time.time - _flyBonusFetchTime > 0.25f)
        {
            _flyBonusFetchTime = Time.time;
            _cachedFlyBonus = SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.LaundryFlySpeed);
        }
        return _cachedFlyBonus;
    }

    private static WaitForSeconds GetGroundWait(float duration)
    {
        if (_groundWait == null || !Mathf.Approximately(_groundWaitValue, duration))
        {
            _groundWaitValue = duration;
            _groundWait = new WaitForSeconds(duration);
        }
        return _groundWait;
    }

    private static bool IsSkillPanelOpen()
    {
        if (_cachedUI == null && Time.time >= _nextUISearchTime)
        {
            _cachedUI = FindFirstObjectByType<GameManagerUI>();
            if (_cachedUI == null) _nextUISearchTime = Time.time + 1f;
        }
        return _cachedUI != null && _cachedUI._isSkillPanelOpen;
    }

    private void Awake()
    {
        _originalScale = transform.localScale;
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _myCollider = GetComponent<Collider2D>();
        _myRb = GetComponent<Rigidbody2D>();
        
        if (dirtySprite == null && _spriteRenderer != null) dirtySprite = _spriteRenderer.sprite;
    }

    private void OnEnable()
    {
        if (currentState == LaundryState.Dirty)
        {
            if (!LaundryBot.AllDirtyLaundries.Contains(this))
                LaundryBot.AllDirtyLaundries.Add(this);
        }
    }

    private void OnDisable()
    {
        LaundryBot.AllDirtyLaundries.Remove(this);
        ResetState();
    }

    public void ResetState()
    {
        if (_decayCoroutine != null)
        {
            StopCoroutine(_decayCoroutine);
            _decayCoroutine = null;
        }

        if (_flightCoroutine != null)
        {
            StopCoroutine(_flightCoroutine);
            _flightCoroutine = null;
        }

        _timer = 0f;
        _jumpTimer = 0f;
        _groundDropTime = 0f;

        _throwDuration = 0.8f;
        _arcHeight = 2.5f;
        _flySpeed = 12f;

        _isLanding = false;
        _isCollected = false;
        _isJumpingUp = false;
        _isBasketDump = false;
        _isHeadingToMachine = false;
        _isFlyingToDryerTarget = false;
        _isFlyingToBelt = false;

        _reservedMachine = null;
        _assignedTargetTransform = null;
        _machineTarget = null;
        _myInventoryData = null;

        transform.localScale = _originalScale;
        transform.rotation = Quaternion.identity;

        if (_spriteRenderer != null)
        {
            _spriteRenderer.color = Color.white;
        }

        if (_myCollider != null)
        {
            _myCollider.enabled = true;
        }

        if (_myRb != null)
        {
            _myRb.linearVelocity = Vector2.zero;
            _myRb.angularVelocity = 0f;
            _myRb.bodyType = RigidbodyType2D.Kinematic;
        }

        currentState = LaundryState.Dirty;
        _currentDirtiness = 2f;
        _currentWetness = 0f;
        ironQualityScore = 0;

        UpdateSpriteByState();
    }

    private void RestoreFullOpacity()
    {
        if (_spriteRenderer == null) return;
        Color c = _spriteRenderer.color;
        c.a = 1f;
        _spriteRenderer.color = c;
    }

    public void SetState(LaundryState state)
    {
        currentState = state;
        if (state == LaundryState.Wet || state == LaundryState.Clean)
        {
            _currentDirtiness = 0f;
        }
        RestoreFullOpacity();
        UpdateSpriteByState();
    }

    private void UpdateSpriteByState()
    {
        if (_spriteRenderer == null) return;
        
        switch (currentState)
        {
            case LaundryState.Dirty:
                if (dirtySprite != null) _spriteRenderer.sprite = dirtySprite;
                break;
            case LaundryState.Wet:
                if (wetSprite != null) _spriteRenderer.sprite = wetSprite;
                _currentWetness = maxWetness;
                break;
            case LaundryState.Clean:
                if (drySprite != null) _spriteRenderer.sprite = drySprite;
                break;
        }
    }

    public void ApplyIronQuality(int quality)
    {
        bool firstIroning = ironQualityScore <= 0;
        ironQualityScore = quality;

        if (firstIroning && quality > 0 && QuestManager.Instance != null)
        {
            QuestManager.Instance.NotifyProgress(QuestObjectiveType.IronLaundries, 1);
        }

        TryAutoFlyToAvailableBelt();
    }

    private ConveyorBeltMachine FindClosestBelt()
    {
        ConveyorBeltMachine belt = IronedDeliveryZone.Instance != null
            ? IronedDeliveryZone.Instance.GetClosestAvailableBelt(transform.position)
            : ConveyorBeltMachine.GetClosestAvailableBelt(transform.position);

        if (debugBeltSelection)
        {
            var all = ConveyorBeltMachine.AllBelts;
            Debug.Log($"[BeltDebug] Çamaşır konumu: {transform.position} | Sahnedeki kayıtlı bant sayısı: {all.Count} | Seçilen: {(belt != null ? belt.name : "YOK")}");
            for (int i = 0; i < all.Count; i++)
            {
                ConveyorBeltMachine b = all[i];
                if (b == null) continue;
                float dist = Vector2.Distance(b.EntryPoint.position, transform.position);
                Debug.Log($"[BeltDebug]   {b.name} | Unlocked={b.IsUnlocked} | CanAccept={b.CanAcceptLaundry} | Mesafe={dist:F2} | Entry={b.EntryPoint.position}");
            }
        }

        return belt;
    }

    private void Update()
    {
        if (_isFlyingToDryerTarget || _isFlyingToBelt) return;

        if (!_isLanding && !_isCollected && !_isBasketDump) return;

        if (_isBasketDump)
        {
            _timer += Time.deltaTime;
            float linearProgress = _timer / _throwDuration;
            transform.Rotate(Vector3.forward * _rotationSpeed * Time.deltaTime);

            if (linearProgress >= 1f || (transform.position - _targetPos).sqrMagnitude < 0.0225f)
            {
                if (LaundryPool.Instance != null) LaundryPool.Instance.Despawn(gameObject); else Destroy(gameObject);
                return; 
            }
            else
            {
                Vector3 currentLinear = Vector3.Lerp(_startPos, _targetPos, linearProgress);
                transform.position = new Vector3(currentLinear.x, currentLinear.y + (Mathf.Sin(linearProgress * Mathf.PI) * _arcHeight), currentLinear.z);
                return; 
            }
        }

        if (_isLanding)
        {
            _timer += Time.deltaTime;
            float linearProgress = _timer / _throwDuration;

            if (linearProgress >= 1f)
            {
                transform.position = _targetPos;
                _isLanding = false;

                _groundDropTime = Time.time;
                if (_myRb != null) _myRb.bodyType = RigidbodyType2D.Kinematic;
                if (_myCollider != null) _myCollider.enabled = true; 

                if (!_isBasketDump && !_isCollected)
                {
                    _decayCoroutine = StartCoroutine(GroundDecayRoutine());
                }
            }
            else
            {
                Vector3 currentLinear = Vector3.Lerp(_startPos, _targetPos, linearProgress);
                transform.position = new Vector3(currentLinear.x, currentLinear.y + (Mathf.Sin(linearProgress * Mathf.PI) * _arcHeight), currentLinear.z);
            }
        }

        if (_isCollected && _isJumpingUp)
        {
            _jumpTimer += Time.deltaTime;
            float progress = _jumpTimer / _jumpDuration;
            transform.Rotate(Vector3.forward * _rotationSpeed * Time.deltaTime);

            if (progress >= 1f) _isJumpingUp = false; 
            else transform.position = new Vector3(_jumpStartPos.x, _jumpStartPos.y + (Mathf.Sin(progress * Mathf.PI) * _jumpForce), _jumpStartPos.z);
        }
        else if (_isCollected && !_isJumpingUp)
        {
            if (currentState == LaundryState.Dirty)
            {
                transform.Rotate(Vector3.forward * _rotationSpeed * Time.deltaTime);
                Vector3 destinationPos = _assignedTargetTransform != null ? _assignedTargetTransform.position : transform.position;
                float speedBonus = GetFlySpeedBonus();
                transform.position = Vector3.MoveTowards(transform.position, destinationPos, _flySpeed * (1f + speedBonus) * Time.deltaTime);

                if ((transform.position - destinationPos).sqrMagnitude < 0.0625f)
                {
                    int itemValue = _myInventoryData != null ? _myInventoryData.cashValue : 5;
                    bool added = false;

                    if (_isHeadingToMachine)
                    {
                        if (_reservedMachine != null) added = _reservedMachine.TryAddLaundry(_myInventoryData, itemValue, _currentDirtiness, gameObject);
                        else if (WashingMachineManager.Instance != null) added = WashingMachineManager.Instance.TryAddLaundry(_myInventoryData, itemValue, _currentDirtiness, gameObject);

                        if (!added && BasketManager.Instance != null) added = BasketManager.Instance.TryAddLaundryToBasket(itemValue, _currentDirtiness, _myInventoryData, gameObject);
                    }
                    else
                    {
                        if (BasketManager.Instance != null) added = BasketManager.Instance.TryAddLaundryToBasket(itemValue, _currentDirtiness, _myInventoryData, gameObject);
                    }

                    if (!added)
                    {
                        if (GameManager.Instance != null) GameManager.Instance.AddCashOnly(itemValue);
                        if (LaundryPool.Instance != null) LaundryPool.Instance.Despawn(gameObject); else Destroy(gameObject);
                    }
                }
            }
        }
    }

    private IEnumerator FlyToBeltRoutine(ConveyorBeltMachine targetBelt)
    {
        Vector3 start = transform.position;
        Vector3 dest = targetBelt.EntryPoint.position;

        float speedBonus = GetFlySpeedBonus();
        float effectiveSpeed = Mathf.Max(8f, flyToTargetSpeed * (1f + speedBonus * 0.35f));
        float duration = Mathf.Clamp(Vector3.Distance(start, dest) / effectiveSpeed, 0.25f, 0.75f);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (targetBelt == null) break;
            dest = targetBelt.EntryPoint.position;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            Vector3 linear = Vector3.Lerp(start, dest, smoothT);
            float arc = Mathf.Sin(t * Mathf.PI) * 0.65f;
            transform.position = new Vector3(linear.x, linear.y + arc, linear.z);
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 2f) * 18f);

            yield return null;
        }

        transform.rotation = Quaternion.identity;
        _isFlyingToBelt = false;
        _flightCoroutine = null;

        if (targetBelt != null && targetBelt.CanAcceptLaundry)
        {
            targetBelt.ReceiveLaundryFromIron(this);
        }
        else
        {
            ConveyorBeltMachine fallbackBelt = FindClosestBelt();

            if (fallbackBelt != null)
            {
                fallbackBelt.ReceiveLaundryFromIron(this);
            }
            else if (IronedDeliveryZone.Instance != null)
            {
                transform.position = IronedDeliveryZone.Instance.GetDeliveryPosition(transform.position);
                if (_myCollider != null) _myCollider.enabled = true;
                IronedDeliveryZone.Instance.OnLaundryArrived(gameObject, _myInventoryData);
            }
            else
            {
                if (GameManager.Instance != null) GameManager.Instance.AddCashOnly(_myInventoryData != null ? _myInventoryData.cashValue : 10);
                if (LaundryPool.Instance != null) LaundryPool.Instance.Despawn(gameObject); else Destroy(gameObject);
            }
        }
    }

    public bool TryAutoFlyToAvailableBelt()
    {
        if (_isFlyingToBelt || _isFlyingToDryerTarget || _isCollected || _isBasketDump) return false;

        ConveyorBeltMachine availableBelt = FindClosestBelt();

        if (availableBelt != null)
        {
            FlyToConveyorBelt(availableBelt);
            return true;
        }
        return false;
    }

    public void FlyToConveyorBelt(ConveyorBeltMachine belt)
    {
        if (belt == null || _isFlyingToBelt) return;

        if (!gameObject.activeInHierarchy) gameObject.SetActive(true);
        enabled = true;

        if (_decayCoroutine != null) { StopCoroutine(_decayCoroutine); _decayCoroutine = null; }
        RestoreFullOpacity();
        if (_myCollider != null) _myCollider.enabled = false;

        _isFlyingToBelt = true;
        if (_flightCoroutine != null) StopCoroutine(_flightCoroutine);
        _flightCoroutine = StartCoroutine(FlyToBeltRoutine(belt));
    }

    public void ApplyDrying(float dryAmount)
    {
        if (currentState != LaundryState.Wet || _isCollected || _isBasketDump || _isFlyingToDryerTarget || _isFlyingToBelt) return;

        float boilerMultiplier = BoilerController.Instance != null ? BoilerController.Instance.CurrentDryMultiplier : 1.0f;
        _currentWetness -= (dryAmount * boilerMultiplier);

        if (_currentWetness <= 0f)
        {
            _currentWetness = 0f;
            SetState(LaundryState.Clean);

            if (QuestManager.Instance != null)
            {
                QuestManager.Instance.NotifyProgress(QuestObjectiveType.DryLaundries, 1);
            }

            OnAnyLaundryDried?.Invoke();

            if (floatingPopupPrefab != null && gameObject.activeInHierarchy)
            {
                Vector3 spawnPos = transform.position + new Vector3(0f, 0.45f, 0f);
                GameObject textObj = LaundryPool.Instance != null 
                    ? LaundryPool.Instance.Spawn(floatingPopupPrefab, spawnPos) 
                    : Instantiate(floatingPopupPrefab, spawnPos, Quaternion.identity);

                if (textObj.TryGetComponent<FloatingText>(out FloatingText ft))
                {
                    ft.Setup("DRIED!", new Color(0.2f, 0.95f, 1f, 1f));
                }
            }
        }
    }

    private bool IsDirectToMachineUnlocked()
    {
        if (SkillTreeManager.Instance == null) return false;
        return SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.DirectToMachine) > 0;
    }

    public void ApplyExternalDirtiness(float extraDirt)
    {
        if (extraDirt <= 0.05f || _isCollected || _isBasketDump || currentState != LaundryState.Dirty) return;

        _currentDirtiness += extraDirt;

        if (_spriteRenderer != null)
        {
            Color current = _spriteRenderer.color;
            _spriteRenderer.color = Color.Lerp(current, new Color(0.45f, 0.35f, 0.25f, current.a), 0.35f);
        }

        if (floatingPopupPrefab != null && gameObject.activeInHierarchy)
        {
            Vector3 spawnPos = transform.position + new Vector3(0f, 0.35f, 0f);
            GameObject textObj = LaundryPool.Instance != null 
                ? LaundryPool.Instance.Spawn(floatingPopupPrefab, spawnPos) 
                : Instantiate(floatingPopupPrefab, spawnPos, Quaternion.identity);

            if (textObj.TryGetComponent<FloatingText>(out FloatingText ft))
            {
                Color dirtColor = new Color(0.75f, 0.55f, 0.2f, 1f);
                ft.Setup($"+{extraDirt:F0} Dirt!", dirtColor);
            }
        }
    }

    public void InitializeThrow(Vector3 start, Vector3 target, Transform machine, LaundryData data)
    {
        _startPos = start;
        _targetPos = target;
        _machineTarget = machine;
        _myInventoryData = data;
        
        transform.position = start;
        transform.localScale = _originalScale;
        transform.rotation = Quaternion.identity;

        _timer = 0f;
        _isLanding = true;
        _isCollected = false;
        _isJumpingUp = false; 
        _isBasketDump = false; 
        _isHeadingToMachine = false;
        _isFlyingToDryerTarget = false;
        _isFlyingToBelt = false;

        if (_myRb != null) _myRb.bodyType = RigidbodyType2D.Kinematic; 
        if (_myCollider != null) _myCollider.enabled = false;

        if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();

        if (_spriteRenderer != null)
        {
            if (_myInventoryData != null && _myInventoryData.randomizeColor)
            {
                _spriteRenderer.color = Color.HSVToRGB(Random.Range(0f, 1f), Random.Range(0.2f, 0.6f), Random.Range(0.85f, 1f));
            }
            else
            {
                _spriteRenderer.color = Color.white;
            }
        }

        _currentDirtiness = (currentState == LaundryState.Wet || currentState == LaundryState.Clean) 
            ? 0f 
            : (data != null ? data.baseDirtiness : 2f);

        UpdateSpriteByState();
    }

    public void InitializeBasketDump(Vector3 start, Vector3 target, float customSpeed, float customArc, float carriedDirtiness = 2f)
    {
        _startPos = start;
        _targetPos = target;
        _machineTarget = null; 
        _myInventoryData = null;

        transform.position = start;
        transform.localScale = _originalScale;

        _timer = 0f;
        _throwDuration = 0.45f; 
        _arcHeight = customArc;  
        _flySpeed = customSpeed;

        _isLanding = true; 
        _isCollected = false;
        _isJumpingUp = false; 
        _isBasketDump = true; 
        _isHeadingToMachine = false;
        _isFlyingToDryerTarget = false;
        _isFlyingToBelt = false;

        _currentDirtiness = carriedDirtiness;
        if (_myRb != null) _myRb.bodyType = RigidbodyType2D.Kinematic;
        _rotationSpeed = Random.Range(720f, 1080f) * (Random.value > 0.5f ? 1f : -1f);
    }

    private IEnumerator GroundDecayRoutine()
    {
        float extraWait = SkillTreeManager.Instance != null ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.GroundDecayDuration) : 0f;
        yield return GetGroundWait(BASE_GROUND_WAIT_DURATION + extraWait);

        float elapsed = 0f;
        Color startCol = _spriteRenderer != null ? _spriteRenderer.color : Color.white;

        while (elapsed < FADE_OUT_DURATION)
        {
            if (_isCollected || _isFlyingToDryerTarget || _isFlyingToBelt)
            {
                RestoreFullOpacity();
                _decayCoroutine = null;
                yield break;
            }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / FADE_OUT_DURATION);
            float alpha = Mathf.Lerp(1f, 0f, t);

            // Opaklık çok azalana kadar (son %12'ye kadar) mouse ile toplanabilsin
            if (alpha <= 0.12f && _myCollider != null && _myCollider.enabled)
            {
                _myCollider.enabled = false;
            }

            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = new Color(startCol.r, startCol.g, startCol.b, alpha);
            }
            yield return null;
        }

        if (_myCollider != null) _myCollider.enabled = false;
        _decayCoroutine = null;

        if (GameManager.Instance != null) GameManager.Instance.DecreaseGroundLaundry();
        if (LaundryPool.Instance != null) LaundryPool.Instance.Despawn(gameObject); else Destroy(gameObject);
    }

    private void OnMouseEnter()
    {
        if (IsSkillPanelOpen()) return;
        TryTriggerCollection();
    }

    public bool CollectByBot() { return TryTriggerCollection(); }

    private bool TryTriggerCollection()
    {
        if (!isActiveAndEnabled) return false;
        if (_isBasketDump || _isLanding || _isCollected || _isFlyingToDryerTarget || _isFlyingToBelt) return false;

        if (currentState == LaundryState.Wet) return false;

        if (currentState == LaundryState.Clean)
        {
            if (ironQualityScore > 0 && TryAutoFlyToAvailableBelt())
            {
                return true;
            }

            if (DryerTargetZone.Instance != null)
            {
                FlyToDryerTarget(DryerTargetZone.Instance.TargetPoint.position);
                return true;
            }
            return false;
        }

        float timeOnGround = Time.time - _groundDropTime;
        float groundAccumulation = SkillTreeManager.Instance != null ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.GroundDirtinessAccumulation) : 0f;
        _currentDirtiness += (0.25f + groundAccumulation) * timeOnGround;

        _isHeadingToMachine = false;
        _assignedTargetTransform = null;
        _reservedMachine = null;

        if (IsDirectToMachineUnlocked() && WashingMachineManager.Instance != null && WashingMachineManager.Instance.TryReserveSlotOnAvailableMachine(out WashingMachine reservedMach, out Transform machineTarget))
        {
            _isHeadingToMachine = true;
            _reservedMachine = reservedMach;
            _assignedTargetTransform = machineTarget;
        }
        if (!_isHeadingToMachine)
        {
            if (BasketManager.Instance == null || BasketManager.Instance.IsBasketBusy || !BasketManager.Instance.TryReserveSlot()) return false;
            _assignedTargetTransform = BasketManager.Instance.BasketTarget;
        }

        if (_decayCoroutine != null) { StopCoroutine(_decayCoroutine); _decayCoroutine = null; }
        RestoreFullOpacity();

        if (SoundManager.Instance != null) SoundManager.Instance.PlayCollectSound();
        
        _isCollected = true;
        _isJumpingUp = true;
        _jumpTimer = 0f;
        _jumpStartPos = transform.position; 
        _rotationSpeed = Random.Range(500f, 900f) * (Random.value > 0.5f ? 1f : -1f);

        int rawCash = _myInventoryData != null ? _myInventoryData.cashValue : 5;
        int earnedCash = Mathf.Max(1, Mathf.RoundToInt(rawCash * groundCollectCashRatio));

        if (GameManager.Instance != null)
        {
            GameManager.Instance.DecreaseGroundLaundry();
            GameManager.Instance.RegisterCollectedLaundry();
            GameManager.Instance.AddCashOnly(earnedCash); 
        }

        if (floatingPopupPrefab != null)
        {
            GameObject textObj = LaundryPool.Instance != null ? LaundryPool.Instance.Spawn(floatingPopupPrefab, transform.position) : Instantiate(floatingPopupPrefab, transform.position, Quaternion.identity);
            if (textObj.TryGetComponent<FloatingText>(out FloatingText ft))
            {
                ft.Setup($"+${earnedCash}", new Color(0.2f, 1f, 0.2f, 1f));
            }
        }

        return true;
    }

    public void FlyToDryerTarget(Vector3 destination)
    {
        if (_isFlyingToDryerTarget) return;

        if (!gameObject.activeInHierarchy)
        {
            gameObject.SetActive(true);
        }
        enabled = true;

        if (_decayCoroutine != null) { StopCoroutine(_decayCoroutine); _decayCoroutine = null; }
        RestoreFullOpacity();
        if (_myCollider != null) _myCollider.enabled = false;

        _isFlyingToDryerTarget = true;
        if (_flightCoroutine != null) StopCoroutine(_flightCoroutine);
        _flightCoroutine = StartCoroutine(WindFlightRoutine(destination));
    }

    private IEnumerator WindFlightRoutine(Vector3 dest)
    {
        Vector3 groundStart = transform.position;
        Vector3 toTarget = (dest - groundStart);
        Vector3 targetDir = toTarget.normalized;

        Vector3 oppositeDir = -targetDir;
        float backwardForce = Random.Range(0.6f, 1.1f);
        float liftHeight = Random.Range(1.2f, 1.8f);

        Vector3 driftApexPos = groundStart + (oppositeDir * backwardForce) + (Vector3.up * liftHeight);

        float driftDuration = Random.Range(0.32f, 0.42f);
        float driftElapsed = 0f;

        float tiltSide = Mathf.Sign(oppositeDir.x == 0 ? 1f : oppositeDir.x);

        while (driftElapsed < driftDuration)
        {
            driftElapsed += Time.deltaTime;
            float t = driftElapsed / driftDuration;

            float smoothT = Mathf.Sin(t * Mathf.PI * 0.5f);
            transform.position = Vector3.Lerp(groundStart, driftApexPos, smoothT);

            float recoilAngle = Mathf.Sin(t * Mathf.PI) * (35f * tiltSide);
            transform.rotation = Quaternion.Euler(0f, 0f, recoilAngle);

            float recoilStretch = 1f + Mathf.Sin(t * Mathf.PI) * 0.2f;
            transform.localScale = new Vector3(_originalScale.x / recoilStretch, _originalScale.y * recoilStretch, _originalScale.z);

            yield return null;
        }

        Vector3 swoopStart = transform.position;
        float speedBonus = GetFlySpeedBonus();
        float effectiveSpeed = Mathf.Max(6f, flyToTargetSpeed * (1f + speedBonus * 0.3f));
        float flightDuration = Mathf.Clamp(Vector3.Distance(swoopStart, dest) / effectiveSpeed, 0.6f, 1.3f);
        float flightElapsed = 0f;

        Vector3 perpDir = Vector3.Cross(targetDir, Vector3.forward).normalized;
        float curveStrength = Random.Range(1.0f, 1.6f);
        float waveFreq = Random.Range(8f, 12f);

        while (flightElapsed < flightDuration)
        {
            flightElapsed += Time.deltaTime;
            float t = flightElapsed / flightDuration;

            float smoothProgress = Mathf.SmoothStep(0f, 1f, t);
            Vector3 linearPos = Vector3.Lerp(swoopStart, dest, smoothProgress);

            float curveArc = Mathf.Sin(t * Mathf.PI) * curveStrength;
            float wobble = Mathf.Sin(t * waveFreq) * 0.2f * (1f - t);

            Vector3 currentPos = linearPos + (perpDir * curveArc) + (Vector3.up * wobble);
            transform.position = currentPos;

            float glideSway = Mathf.Cos(t * waveFreq) * 22f;
            float flightAngle = (Mathf.Atan2(targetDir.y, targetDir.x) * Mathf.Rad2Deg) - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(glideSway, flightAngle, t * 0.4f));

            float breezeScale = 1f + Mathf.Sin(t * waveFreq) * 0.12f;
            transform.localScale = new Vector3(_originalScale.x * breezeScale, _originalScale.y / breezeScale, _originalScale.z);

            yield return null;
        }

        transform.position = dest;
        transform.localScale = _originalScale;
        transform.rotation = Quaternion.identity;

        int earnedCash = _myInventoryData != null ? _myInventoryData.cashValue : 10;

        if (DryerTargetZone.Instance != null)
        {
            DryerTargetZone.Instance.OnLaundryDelivered(earnedCash, gameObject, _myInventoryData);
        }
        else
        {
            if (LaundryPool.Instance != null) LaundryPool.Instance.Despawn(gameObject); else Destroy(gameObject);
        }
    }

    public bool IsAvailableForBot => isActiveAndEnabled && !_isBasketDump && !_isLanding && !_isCollected && !_isFlyingToDryerTarget && !_isFlyingToBelt && currentState == LaundryState.Dirty;

    public bool IsAvailableForIroning => 
        isActiveAndEnabled && 
        !_isLanding && 
        !_isCollected && 
        !_isBasketDump && 
        !_isFlyingToDryerTarget && 
        !_isFlyingToBelt &&
        ironQualityScore <= 0;
}