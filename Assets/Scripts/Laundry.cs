using System.Collections;
using UnityEngine;

public class LaundryBomb : MonoBehaviour
{
    [Header("Juice & Popups")]
    [Tooltip("Outline/Glow ayarları yapılmış TextMeshPro içeren FloatingText Prefab'i")]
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

    private bool _isJumpingUp = false;      
    private float _jumpTimer = 0f;
    private float _jumpDuration = 0.2f;    
    private float _jumpForce = 2.5f;        
    private float _rotationSpeed;           
    private Vector3 _jumpStartPos;

    private bool _isBasketDump = false;

    private bool _isHeadingToMachine = false;
    private WashingMachine _reservedMachine;
    private Transform _assignedTargetTransform;

    private Coroutine _decayCoroutine;
    [SerializeField] private float BASE_GROUND_WAIT_DURATION = 5.0f;
    private const float FADE_OUT_DURATION = 0.8f;

    // 1:1 Sistem: Başlangıç taban kirliliği
    private float _currentDirtiness = 2f; 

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

        // Kirlilik artış pop-up'ı (Yeni Prefab Üzerinden)
        if (floatingPopupPrefab != null)
        {
            Vector3 spawnPos = transform.position + new Vector3(0f, 0.35f, 0f);
            GameObject textObj = Instantiate(floatingPopupPrefab, spawnPos, Quaternion.identity);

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

        _spriteRenderer = GetComponent<SpriteRenderer>();
        _myCollider = GetComponent<Collider2D>();

        if (_myInventoryData != null && _myInventoryData.randomizeColor && _spriteRenderer != null)
        {
            float randomHue = Random.Range(0f, 1f);
            float randomSaturation = Random.Range(0.2f, 0.6f);
            float randomValue = Random.Range(0.85f, 1f);
            _spriteRenderer.color = Color.HSVToRGB(randomHue, randomSaturation, randomValue);
        }

        // 1:1 Tek Değer Kirlilik: LaundryData.baseDirtiness doğrudan atanır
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

        _spriteRenderer = GetComponent<SpriteRenderer>();
        _myCollider = GetComponent<Collider2D>();
        _rotationSpeed = Random.Range(720f, 1080f) * (Random.value > 0.5f ? 1f : -1f);
    }

    private void Update()
    {
        if (!_isLanding && !_isCollected && !_isBasketDump)
        {
            float groundAccumulation = SkillTreeManager.Instance != null 
                ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.GroundDirtinessAccumulation) 
                : 0f;
            
            // Yerde kaldıkça saniyede 0.25 (yani 4 saniyede +1 deterjan) ekler
            _currentDirtiness += (0.25f + groundAccumulation) * Time.deltaTime; 
        }

        if (_isBasketDump)
        {
            _timer += Time.deltaTime;
            float linearProgress = _timer / _throwDuration;

            transform.Rotate(Vector3.forward * _rotationSpeed * Time.deltaTime);

            if (linearProgress >= 1f || Vector3.Distance(transform.position, _targetPos) < 0.15f)
            {
                Destroy(gameObject); 
                return; 
            }
            else
            {
                Vector3 currentLinear = Vector3.Lerp(_startPos, _targetPos, linearProgress);
                float height = Mathf.Sin(linearProgress * Mathf.PI) * _arcHeight;
                transform.position = new Vector3(currentLinear.x, currentLinear.y + height, currentLinear.z);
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

                if (!_isBasketDump && !_isCollected)
                {
                    _decayCoroutine = StartCoroutine(GroundDecayRoutine());
                }
            }
            else
            {
                Vector3 currentLinear = Vector3.Lerp(_startPos, _targetPos, linearProgress);
                float height = Mathf.Sin(linearProgress * Mathf.PI) * _arcHeight;
                transform.position = new Vector3(currentLinear.x, currentLinear.y + height, currentLinear.z);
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
                float height = Mathf.Sin(progress * Mathf.PI) * _jumpForce;
                transform.position = new Vector3(_jumpStartPos.x, _jumpStartPos.y + height, _jumpStartPos.z);
            }
        }
        else if (_isCollected && !_isJumpingUp)
        {
            transform.Rotate(Vector3.forward * _rotationSpeed * Time.deltaTime);

            Vector3 destinationPos = _assignedTargetTransform != null ? _assignedTargetTransform.position : transform.position;

            float speedBonus = SkillTreeManager.Instance != null 
                ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.LaundryFlySpeed) 
                : 0f;
            float currentMoveSpeed = _flySpeed * (1f + speedBonus);

            transform.position = Vector3.MoveTowards(transform.position, destinationPos, currentMoveSpeed * Time.deltaTime);

            // HEDEFE VARIŞ KONTROLÜ
            if (Vector3.Distance(transform.position, destinationPos) < 0.25f)
            {
                int itemValue = _myInventoryData != null ? _myInventoryData.cashValue : 5;

                if (_isHeadingToMachine)
                {
                    bool added = false;
                    // Önce rezervasyon yaptığı makineye girmeyi dener
                    if (_reservedMachine != null)
                    {
                        added = _reservedMachine.TryAddLaundry(itemValue, _currentDirtiness);
                    }
                    // Eğer o makine o sırada bozulduysa başka uygun makineye dener
                    else if (WashingMachineManager.Instance != null)
                    {
                        added = WashingMachineManager.Instance.TryAddLaundry(itemValue, _currentDirtiness);
                    }

                    if (!added && BasketManager.Instance != null)
                    {
                        BasketManager.Instance.TryAddLaundryToBasket(itemValue, _currentDirtiness);
                    }
                }
                else
                {
                    // DÜZELTİLEN KISIM: Çamaşır sepete vardı, sepete ekle!
                    if (BasketManager.Instance != null)
                    {
                        BasketManager.Instance.TryAddLaundryToBasket(itemValue, _currentDirtiness);
                    }
                }
                
                Destroy(gameObject); 
            }
        }
    }

    private IEnumerator GroundDecayRoutine()
    {
        float extraWait = SkillTreeManager.Instance != null 
            ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.GroundDecayDuration) 
            : 0f;

        float totalWaitDuration = BASE_GROUND_WAIT_DURATION + extraWait;

        yield return new WaitForSeconds(totalWaitDuration);

        if (_myCollider != null) _myCollider.enabled = false;

        float elapsed = 0f;
        Color startCol = _spriteRenderer != null ? _spriteRenderer.color : Color.white;

        while (elapsed < FADE_OUT_DURATION)
        {
            elapsed += Time.deltaTime;
            if (_spriteRenderer != null)
            {
                float alpha = Mathf.Lerp(1f, 0f, elapsed / FADE_OUT_DURATION);
                _spriteRenderer.color = new Color(startCol.r, startCol.g, startCol.b, alpha);
            }
            yield return null;
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.DecreaseGroundLaundry();
        }

        Destroy(gameObject);
    }

    private void OnMouseEnter()
    {
        if (FindFirstObjectByType<GameManagerUI>() != null && FindFirstObjectByType<GameManagerUI>()._isSkillPanelOpen) return;
        TryTriggerCollection();
    }

    public bool CollectByBot()
    {
        return TryTriggerCollection();
    }

    private bool TryTriggerCollection()
    {
        if (_isBasketDump || _isLanding || _isCollected) return false;

        _isHeadingToMachine = false;
        _assignedTargetTransform = null;
        _reservedMachine = null;

        if (IsDirectToMachineUnlocked() && WashingMachineManager.Instance != null)
        {
            if (WashingMachineManager.Instance.TryReserveSlotOnAvailableMachine(out WashingMachine reservedMach, out Transform machineTarget))
            {
                _isHeadingToMachine = true;
                _reservedMachine = reservedMach;
                _assignedTargetTransform = machineTarget;
            }
        }

        if (!_isHeadingToMachine)
        {
            if (BasketManager.Instance == null || BasketManager.Instance.IsBasketBusy) return false;
            if (!BasketManager.Instance.TryReserveSlot()) return false;

            _assignedTargetTransform = BasketManager.Instance.BasketTarget;
        }

        if (_decayCoroutine != null)
        {
            StopCoroutine(_decayCoroutine);
            _decayCoroutine = null;
        }

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayCollectSound();
        }
        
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

        // Para pop-up'ı (Yeni Prefab Üzerinden)
        if (floatingPopupPrefab != null)
        {
            GameObject textObj = Instantiate(floatingPopupPrefab, transform.position, Quaternion.identity);

            if (textObj.TryGetComponent<FloatingText>(out FloatingText ft))
            {
                Color cashColor = new Color(0.2f, 1f, 0.2f, 1f); 
                ft.Setup($"+${earnedCash}", cashColor);
            }
        }

        return true;
    }

    public bool IsAvailableForBot => !_isBasketDump && !_isLanding && !_isCollected;
}