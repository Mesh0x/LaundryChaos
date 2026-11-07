using System.Collections;
using UnityEngine;

public class LaundryBomb : MonoBehaviour
{
    public enum LaundryState { Dirty, Wet, Clean }
    
    [Header("Durum (Otomatik Atanır)")]
    public LaundryState currentState = LaundryState.Dirty;

    [Header("Juice & Popups")]
    [SerializeField] private GameObject floatingPopupPrefab;

    private Transform _machineTarget;
    private Vector3 _startPos;
    private Vector3 _targetPos;
    
    private float _throwDuration = 0.8f;
    private float _arcHeight = 2.5f;
    private float _flySpeed = 12f;
    
    private float _timer = 0f;
    private bool _isLanding = false;
    private bool _isCollected = false;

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
    [SerializeField] private float BASE_GROUND_WAIT_DURATION = 5.0f;
    private const float FADE_OUT_DURATION = 0.8f;

    private float _currentDirtiness = 2f; 
    private float _groundDropTime = 0f; // Yere düştüğü anı kaydeder (Performans için)

    private void Awake()
    {
        _originalScale = transform.localScale;
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _myCollider = GetComponent<Collider2D>();
        _myRb = GetComponent<Rigidbody2D>();
    }

    public void SetState(LaundryState state)
    {
        currentState = state;
    }

    private bool IsDirectToMachineUnlocked()
    {
        if (SkillTreeManager.Instance == null) return false;
        return SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.DirectToMachine) > 0;
    }

    public void ApplyExternalDirtiness(float extraDirt)
    {
        if (_isCollected || _isBasketDump) return;

        _currentDirtiness += extraDirt;

        if (_spriteRenderer != null)
        {
            Color current = _spriteRenderer.color;
            _spriteRenderer.color = Color.Lerp(current, new Color(0.45f, 0.35f, 0.25f, current.a), 0.35f);
        }

        if (floatingPopupPrefab != null && gameObject.activeInHierarchy)
        {
            Vector3 spawnPos = transform.position + new Vector3(0f, 0.35f, 0f);
            GameObject textObj = LaundryPool.Instance != null ? LaundryPool.Instance.Spawn(floatingPopupPrefab, spawnPos) : Instantiate(floatingPopupPrefab, spawnPos, Quaternion.identity);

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
        _timer = 0f;
        _isLanding = true;
        _isCollected = false;
        _isJumpingUp = false; 
        _isBasketDump = false; 
        _isHeadingToMachine = false;

        if (_myRb != null) _myRb.isKinematic = true; // Havada uçarken fiziği kapat
        if (_myCollider != null) _myCollider.enabled = false;

        if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();

        if (_myInventoryData != null && _myInventoryData.randomizeColor && _spriteRenderer != null)
        {
            _spriteRenderer.color = Color.HSVToRGB(Random.Range(0f, 1f), Random.Range(0.2f, 0.6f), Random.Range(0.85f, 1f));
        }

        _currentDirtiness = data != null ? data.baseDirtiness : 2f;
    }

    public void InitializeBasketDump(Vector3 start, Vector3 target, float customSpeed, float customArc, float carriedDirtiness = 2f)
    {
        _startPos = start;
        _targetPos = target;
        _machineTarget = null; 
        _myInventoryData = null;

        transform.position = start;
        _timer = 0f;
        _throwDuration = 0.45f; 
        _arcHeight = customArc;  
        _flySpeed = customSpeed;

        _isLanding = true; 
        _isCollected = false;
        _isJumpingUp = false; 
        _isBasketDump = true; 
        _isHeadingToMachine = false;

        _currentDirtiness = carriedDirtiness;

        if (_myRb != null) _myRb.isKinematic = true;
        
        _rotationSpeed = Random.Range(720f, 1080f) * (Random.value > 0.5f ? 1f : -1f);
    }

    private void Update()
    {
        // PERFORMANS: Çamaşır yerde boş boş duruyorsa Update'i çalıştırma! (Kirliliği Collect olunca hesaplayacağız)
        if (!_isLanding && !_isCollected && !_isBasketDump) return;

        if (_isBasketDump)
        {
            _timer += Time.deltaTime;
            float linearProgress = _timer / _throwDuration;
            transform.Rotate(Vector3.forward * _rotationSpeed * Time.deltaTime);

            if (linearProgress >= 1f || Vector3.Distance(transform.position, _targetPos) < 0.15f)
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

                // YERE DÜŞTÜ - FİZİĞİ DONDUR VE SAATİ KAYDET
                _groundDropTime = Time.time;
                if (_myRb != null) _myRb.isKinematic = true; // Yerde yatan binlerce obje fizikle hesaplanmasın
                if (_myCollider != null) _myCollider.enabled = true; // Sadece tıklama/algılama için açık kalsın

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
            else
            {
                transform.position = new Vector3(_jumpStartPos.x, _jumpStartPos.y + (Mathf.Sin(progress * Mathf.PI) * _jumpForce), _jumpStartPos.z);
            }
        }
        else if (_isCollected && !_isJumpingUp)
        {
            if (currentState == LaundryState.Dirty)
            {
                transform.Rotate(Vector3.forward * _rotationSpeed * Time.deltaTime);
                Vector3 destinationPos = _assignedTargetTransform != null ? _assignedTargetTransform.position : transform.position;

                float speedBonus = SkillTreeManager.Instance != null ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.LaundryFlySpeed) : 0f;
                transform.position = Vector3.MoveTowards(transform.position, destinationPos, _flySpeed * (1f + speedBonus) * Time.deltaTime);

                if (Vector3.Distance(transform.position, destinationPos) < 0.25f)
                {
                    int itemValue = _myInventoryData != null ? _myInventoryData.cashValue : 5;

                    if (_isHeadingToMachine)
                    {
                        bool added = false;
                        if (_reservedMachine != null) added = _reservedMachine.TryAddLaundry(_myInventoryData, itemValue, _currentDirtiness, gameObject);
                        else if (WashingMachineManager.Instance != null) added = WashingMachineManager.Instance.TryAddLaundry(_myInventoryData, itemValue, _currentDirtiness, gameObject);

                        if (!added && BasketManager.Instance != null) BasketManager.Instance.TryAddLaundryToBasket(itemValue, _currentDirtiness, _myInventoryData, gameObject);
                    }
                    else
                    {
                        if (BasketManager.Instance != null) BasketManager.Instance.TryAddLaundryToBasket(itemValue, _currentDirtiness, _myInventoryData, gameObject);
                    }
                }
            }
            else if (currentState == LaundryState.Wet)
            {
                transform.Rotate(Vector3.forward * _rotationSpeed * Time.deltaTime);
                Vector3 destinationPos = _jumpStartPos + new Vector3(0f, 3.5f, 0f); 
                
                transform.position = Vector3.MoveTowards(transform.position, destinationPos, 8f * Time.deltaTime);
                transform.localScale = Vector3.Lerp(transform.localScale, Vector3.zero, Time.deltaTime * 5f); 

                if (Vector3.Distance(transform.position, destinationPos) < 0.25f || transform.localScale.x < 0.05f)
                {
                    if (DryerRoomManager.Instance != null)
                    {
                        LaundryItemData wetItem = new LaundryItemData(_myInventoryData, _myInventoryData != null ? _myInventoryData.cashValue : 5, _currentDirtiness, false, gameObject);
                        DryerRoomManager.Instance.ReceiveSingleLaundry(wetItem);
                        
                        gameObject.SetActive(false); 
                        transform.localScale = _originalScale; 
                    }
                    else
                    {
                        if (LaundryPool.Instance != null) LaundryPool.Instance.Despawn(gameObject); else Destroy(gameObject); 
                    }
                }
            }
        }
    }

    private IEnumerator GroundDecayRoutine()
    {
        float extraWait = SkillTreeManager.Instance != null ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.GroundDecayDuration) : 0f;
        yield return new WaitForSeconds(BASE_GROUND_WAIT_DURATION + extraWait);
        
        if (_myCollider != null) _myCollider.enabled = false;

        float elapsed = 0f;
        Color startCol = _spriteRenderer != null ? _spriteRenderer.color : Color.white;

        while (elapsed < FADE_OUT_DURATION)
        {
            elapsed += Time.deltaTime;
            if (_spriteRenderer != null) _spriteRenderer.color = new Color(startCol.r, startCol.g, startCol.b, Mathf.Lerp(1f, 0f, elapsed / FADE_OUT_DURATION));
            yield return null;
        }

        if (GameManager.Instance != null) GameManager.Instance.DecreaseGroundLaundry();
        if (LaundryPool.Instance != null) LaundryPool.Instance.Despawn(gameObject); else Destroy(gameObject);
    }

    private void OnMouseEnter()
    {
        if (FindFirstObjectByType<GameManagerUI>() != null && FindFirstObjectByType<GameManagerUI>()._isSkillPanelOpen) return;
        TryTriggerCollection();
    }

    public bool CollectByBot() { return TryTriggerCollection(); }

    private bool TryTriggerCollection()
    {
        if (_isBasketDump || _isLanding || _isCollected) return false;

        // PERFORMANS: Update'de her kare hesaplamak yerine, toplandığı an geçmiş süreyi hesaplayıp kirliliği tek seferde ekliyoruz.
        float timeOnGround = Time.time - _groundDropTime;
        float groundAccumulation = SkillTreeManager.Instance != null ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.GroundDirtinessAccumulation) : 0f;
        _currentDirtiness += (0.25f + groundAccumulation) * timeOnGround;

        _isHeadingToMachine = false;
        _assignedTargetTransform = null;
        _reservedMachine = null;

        if (currentState == LaundryState.Dirty)
        {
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
        }
        else if (currentState == LaundryState.Wet) _assignedTargetTransform = null; 

        if (_decayCoroutine != null) { StopCoroutine(_decayCoroutine); _decayCoroutine = null; }
        if (SoundManager.Instance != null) SoundManager.Instance.PlayCollectSound();
        
        _isCollected = true;
        _isJumpingUp = true;
        _jumpTimer = 0f;
        _jumpStartPos = transform.position; 
        _rotationSpeed = Random.Range(500f, 900f) * (Random.value > 0.5f ? 1f : -1f);

        int earnedCash = _myInventoryData != null ? _myInventoryData.cashValue : 5;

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

    public bool IsAvailableForBot => !_isBasketDump && !_isLanding && !_isCollected;
}