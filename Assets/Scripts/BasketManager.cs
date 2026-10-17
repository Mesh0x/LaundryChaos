using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class BasketManager : MonoBehaviour
{
    public static BasketManager Instance { get; private set; }

    [Header("Basket Target Reference")]
    [SerializeField] private Transform basketTarget; 

    [Header("Laundry Visual Prefab")]
    [SerializeField] private GameObject laundryPrefab; 

    [Header("Basket Counter UI")]
    [SerializeField] private TextMeshPro basketCountText;

    [Header("Basket Sprites")]
    [SerializeField] private Sprite emptyBasketSprite;
    [SerializeField] private Sprite filledBasketSprite;

    [Header("Basket Settings")]
    [SerializeField] private int basketMaxCapacity = 10; 
    [SerializeField] private float basketMoveSpeed = 10f; 
    [SerializeField] private float unloadDelay = 0.15f; 

    [Header("Basket Upgrade (Shop) Settings")]
    [SerializeField] private int baseUpgradeCost = 60; 
    [SerializeField] private float upgradeCostMultiplier = 1.6f; 
    [SerializeField] private int capacityIncreaseStep = 5; 
    private int _currentUpgradeCost;

    [Header("Visual Juice Settings")]
    [SerializeField] private float dumpRotationAngle = 90f;
    [SerializeField] private float rotationSpeed = 5f; 

    [Header("Sorting Layer Ayari")]
    [SerializeField] private string flyingLaundryLayerName = "Fx";

    [Header("Görsel Vurgu")]
    [SerializeField] private Color highlightColor = new Color(1f, 1f, 0.5f, 1f);
    [SerializeField] private float outlineWidth = 1.5f;

    private static readonly int OutlineSizeProp = Shader.PropertyToID("_OutlineSize");
    private static readonly int OutlineColorProp = Shader.PropertyToID("_OutlineColor");
    private MaterialPropertyBlock _propBlock;

    private SpriteRenderer _basketSpriteRenderer;
    private Vector3 _originalBasketPos; 
    private int _currentBasketCount = 0;
    private int _reservedCount = 0;

    private Queue<(int cash, float dirtiness)> _basketLaundryData = new Queue<(int, float)>();

    private bool _isMoving = false; 
    private bool _isUnloading = false; 

    public bool IsBasketFull => (_currentBasketCount + _reservedCount) >= basketMaxCapacity;
    public bool IsBasketBusy => _isMoving || _isUnloading;
    public Transform BasketTarget => basketTarget;

    public int CurrentUpgradeCost => _currentUpgradeCost;
    public int BasketMaxCapacity => basketMaxCapacity;

    public static event Action<int, int> OnBasketUpgraded;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        _basketSpriteRenderer = GetComponent<SpriteRenderer>();
        _propBlock = new MaterialPropertyBlock();

        if (emptyBasketSprite == null && _basketSpriteRenderer != null)
        {
            emptyBasketSprite = _basketSpriteRenderer.sprite;
        }

        basketMaxCapacity = PlayerPrefs.GetInt("Saved_BasketCapacity", 10);
        _currentUpgradeCost = PlayerPrefs.GetInt("Saved_BasketUpgradeCost", baseUpgradeCost);
    }

    private void Start()
    {
        _originalBasketPos = transform.position;
        OnBasketUpgraded?.Invoke(basketMaxCapacity, _currentUpgradeCost);
        UpdateBasketCounterDisplay();
        UpdateBasketVisual();
    }

    private void UpdateBasketCounterDisplay()
    {
        if (basketCountText != null)
        {
            basketCountText.text = $"{_currentBasketCount}/{basketMaxCapacity}";
        }
    }

    private void UpdateBasketVisual()
    {
        if (_basketSpriteRenderer == null) return;

        if (_currentBasketCount > 0)
        {
            if (filledBasketSprite != null) _basketSpriteRenderer.sprite = filledBasketSprite;
        }
        else
        {
            if (emptyBasketSprite != null) _basketSpriteRenderer.sprite = emptyBasketSprite;
        }
    }

    public void BuyBasketCapacityUpgrade()
    {
        if (GameManager.Instance == null) return;

        if (GameManager.Instance.CurrentCash >= _currentUpgradeCost)
        {
            GameManager.Instance.SpendCash(_currentUpgradeCost);
            basketMaxCapacity += capacityIncreaseStep;
            _currentUpgradeCost = Mathf.RoundToInt(_currentUpgradeCost * upgradeCostMultiplier);

            PlayerPrefs.SetInt("Saved_BasketCapacity", basketMaxCapacity);
            PlayerPrefs.SetInt("Saved_BasketUpgradeCost", _currentUpgradeCost);
            PlayerPrefs.Save();

            OnBasketUpgraded?.Invoke(basketMaxCapacity, _currentUpgradeCost);
            UpdateBasketCounterDisplay();
        }
    }

    public bool TryReserveSlot()
    {
        if (IsBasketBusy || IsBasketFull) return false;
        _reservedCount++; 
        return true;
    }

    public bool TryAddLaundryToBasket(int cashValue, float dirtinessValue)
    {
        if (_isMoving || _isUnloading) return false;

        if (_reservedCount > 0) _reservedCount--;
        _currentBasketCount++;
        
        _basketLaundryData.Enqueue((cashValue, dirtinessValue));

        UpdateBasketCounterDisplay();
        UpdateBasketVisual();

        MachineFeedback basketFeedback = GetComponent<MachineFeedback>();
        if (basketFeedback != null) basketFeedback.PlayPunchEffect();

        if (_currentBasketCount >= basketMaxCapacity)
        {
            _currentBasketCount = basketMaxCapacity; 
            _reservedCount = 0; 

            if (WashingMachineManager.Instance != null && !WashingMachineManager.Instance.IsMachineFull)
            {
                StartCoroutine(GoToMachineRoutine());
            }
        }

        return true;
    }

    private void OnMouseEnter() { ShowHighlight(true); }
    private void OnMouseExit() { ShowHighlight(false); }

    private void OnMouseDown()
    {
        if (_currentBasketCount == 0 || IsBasketBusy) return;
        if (WashingMachineManager.Instance != null && WashingMachineManager.Instance.IsMachineFull) return; 

        _reservedCount = 0; 
        StartCoroutine(GoToMachineRoutine());
    }

    private void ShowHighlight(bool enable)
    {
        if (_basketSpriteRenderer == null) return;

        _basketSpriteRenderer.GetPropertyBlock(_propBlock);
        _propBlock.SetFloat(OutlineSizeProp, enable ? outlineWidth : 0f);
        _propBlock.SetColor(OutlineColorProp, highlightColor);
        _basketSpriteRenderer.SetPropertyBlock(_propBlock);
    }

    private void Update()
    {
        bool isDirectToMachine = SkillTreeManager.Instance != null && SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.DirectToMachine) > 0;
        if (isDirectToMachine) return;

        if (_currentBasketCount >= basketMaxCapacity && !_isMoving && !_isUnloading)
        {
            if (WashingMachineManager.Instance != null && !WashingMachineManager.Instance.IsMachineFull)
            {
                StartCoroutine(GoToMachineRoutine());
            }
        }
    }

    // DÜZELTİLDİ: Bir makine dolarsa ve sepette hala çamaşır varsa sıradaki boş makineye kayar!
    private IEnumerator GoToMachineRoutine()
    {
        _isMoving = true;

        float basketSpeedBonus = SkillTreeManager.Instance != null ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.BasketSpeed) : 0f;
        float finalMoveSpeed = basketMoveSpeed * (1f + basketSpeedBonus);

        while (_currentBasketCount > 0 && WashingMachineManager.Instance != null && !WashingMachineManager.Instance.IsMachineFull)
        {
            WashingMachine activeTargetMachine = WashingMachineManager.Instance.GetAvailableMachine();
            if (activeTargetMachine == null) break;

            Transform targetTransform = activeTargetMachine.MachineTarget;

            // 1. Uygun olan makinenin önüne git
            while (Vector3.Distance(transform.position, targetTransform.position) > 0.2f)
            {
                transform.position = Vector3.MoveTowards(transform.position, targetTransform.position, finalMoveSpeed * Time.deltaTime);
                yield return null;
            }
            transform.position = targetTransform.position;

            // 2. Sepeti eğ
            _isUnloading = true;
            Quaternion targetRot = Quaternion.Euler(0f, 0f, dumpRotationAngle);
            while (Quaternion.Angle(transform.rotation, targetRot) > 1f)
            {
                transform.rotation = Quaternion.Lerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
                yield return null;
            }
            transform.rotation = targetRot;

            // 3. Bu makine dolana veya sepet bitene kadar içine çamaşır dök
            while (_currentBasketCount > 0 && activeTargetMachine.CanAcceptLaundry)
            {
                int dumpAmount = Mathf.Min(5, _currentBasketCount);
                bool batchAccepted = false;
                Vector3 spawnPos = basketTarget != null ? basketTarget.position : transform.position;

                for (int i = 0; i < dumpAmount; i++)
                {
                    if (_currentBasketCount <= 0 || !activeTargetMachine.CanAcceptLaundry) break;

                    int realValue = 5;
                    float realDirtiness = 2f;
                    if (_basketLaundryData.Count > 0)
                    {
                        var data = _basketLaundryData.Dequeue();
                        realValue = data.cash;
                        realDirtiness = data.dirtiness;
                    }

                    // Doğrudan önünde durduğumuz makineye ekle!
                    if (activeTargetMachine.TryAddLaundry(realValue, realDirtiness))
                    {
                        _currentBasketCount--;
                        UpdateBasketCounterDisplay();
                        UpdateBasketVisual();
                        batchAccepted = true;

                        if (SoundManager.Instance != null)
                        {
                            SoundManager.Instance.PlayBasketDumpSound();
                        }

                        if (laundryPrefab != null)
                        {
                            Vector3 randomOffset = new Vector3(UnityEngine.Random.Range(-0.2f, 0.2f), UnityEngine.Random.Range(-0.2f, 0.2f), 0f);
                            Vector3 finalMachinePos = targetTransform.position + randomOffset;
                            GameObject visualLaundry = Instantiate(laundryPrefab, spawnPos, Quaternion.identity);

                            SpriteRenderer flyingSr = visualLaundry.GetComponent<SpriteRenderer>();
                            if (flyingSr != null)
                            {
                                flyingSr.sortingLayerName = flyingLaundryLayerName;
                                flyingSr.sortingOrder = 100;
                            }

                            LaundryBomb oldBomb = visualLaundry.GetComponent<LaundryBomb>();
                            if (oldBomb != null) Destroy(oldBomb);

                            BasketLaundryEffect fx = visualLaundry.AddComponent<BasketLaundryEffect>();
                            float randomArc = UnityEngine.Random.Range(0.6f, 1.4f);
                            float randomDuration = UnityEngine.Random.Range(0.35f, 0.5f);
                            fx.SetupEffect(spawnPos, finalMachinePos, randomDuration, randomArc);
                        }
                    }
                    else
                    {
                        break;
                    }
                }

                if (batchAccepted) yield return new WaitForSeconds(unloadDelay);
                else break;
            }
        }

        if (_currentBasketCount == 0) _basketLaundryData.Clear();

        // 4. Sepeti düzelt ve başlangıç yerine dön
        Quaternion originalRot = Quaternion.identity; 
        while (Quaternion.Angle(transform.rotation, originalRot) > 1f)
        {
            transform.rotation = Quaternion.Lerp(transform.rotation, originalRot, rotationSpeed * Time.deltaTime);
            yield return null;
        }
        transform.rotation = originalRot; 
        _isUnloading = false; 

        _isMoving = true; 
        while (Vector3.Distance(transform.position, _originalBasketPos) > 0.05f)
        {
            transform.position = Vector3.MoveTowards(transform.position, _originalBasketPos, finalMoveSpeed * Time.deltaTime);
            yield return null;
        }
        transform.position = _originalBasketPos;
        
        _isMoving = false; 
        _reservedCount = 0; 
        UpdateBasketCounterDisplay();
        UpdateBasketVisual();
    }
}