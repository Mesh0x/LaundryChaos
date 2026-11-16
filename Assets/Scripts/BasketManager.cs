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

    [Header("Laundry Visual Prefab (Fallback)")]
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

    // Görev sisteminde "sepeti upgrade et" görevinin enum karşılığı.
    // Senin QuestObjectiveType enum'unda adı farklıysa SADECE burayı değiştir.
    private const QuestObjectiveType UpgradeQuestType = QuestObjectiveType.UpgradeBasket;
    private const int DefaultBasketCapacity = 10;

    private static readonly int OutlineSizeProp = Shader.PropertyToID("_OutlineSize");
    private static readonly int OutlineColorProp = Shader.PropertyToID("_OutlineColor");
    private MaterialPropertyBlock _propBlock;

    private SpriteRenderer _basketSpriteRenderer;
    private Vector3 _originalBasketPos; 
    private int _currentBasketCount = 0;
    private int _reservedCount = 0;

    // GERÇEK ÇAMAŞIR VERİSİ VE FİZİKSEL NESNEYİ SAKLAYAN KUYRUK
    private struct BasketItemEntry
    {
        public int cash;
        public float dirtiness;
        public LaundryData data;
        public GameObject physicalObject;

        public BasketItemEntry(int cash, float dirtiness, LaundryData data, GameObject physicalObject)
        {
            this.cash = cash;
            this.dirtiness = dirtiness;
            this.data = data;
            this.physicalObject = physicalObject;
        }
    }

    private readonly Queue<BasketItemEntry> _basketLaundryQueue = new Queue<BasketItemEntry>();

    private bool _isMoving = false; 
    private bool _isUnloading = false; 
    private Coroutine _currentMoveRoutine;

    public bool IsBasketFull => (_currentBasketCount + _reservedCount) >= basketMaxCapacity;
    public bool IsBasketBusy => _isMoving || _isUnloading;
    public Transform BasketTarget => basketTarget != null ? basketTarget : transform;

    public int CurrentUpgradeCost => _currentUpgradeCost;
    public int BasketMaxCapacity => basketMaxCapacity;

    public static event Action<int, int> OnBasketUpgraded;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        _basketSpriteRenderer = GetComponent<SpriteRenderer>();
        _propBlock = new MaterialPropertyBlock();

        if (emptyBasketSprite == null && _basketSpriteRenderer != null)
        {
            emptyBasketSprite = _basketSpriteRenderer.sprite;
        }

        if (basketCountText == null)
        {
            basketCountText = GetComponentInChildren<TextMeshPro>();
        }

        basketMaxCapacity = PlayerPrefs.GetInt("Saved_BasketCapacity", DefaultBasketCapacity);
        _currentUpgradeCost = PlayerPrefs.GetInt("Saved_BasketUpgradeCost", baseUpgradeCost);

        SeedUpgradeQuestStatIfNeeded();
    }

    // Görev sistemi eklenmeden önce yapılmış upgrade'ler görev sayacına bir kereliğine yazılır
    private void SeedUpgradeQuestStatIfNeeded()
    {
        string statKey = $"QuestStat_Total_{UpgradeQuestType}";
        if (PlayerPrefs.HasKey(statKey)) return;

        int step = Mathf.Max(1, capacityIncreaseStep);
        int pastUpgrades = Mathf.Max(0, (basketMaxCapacity - DefaultBasketCapacity) / step);

        PlayerPrefs.SetInt(statKey, pastUpgrades);
        PlayerPrefs.Save();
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

        if (GameManager.Instance.SpendCash(_currentUpgradeCost))
        {
            basketMaxCapacity += capacityIncreaseStep;
            _currentUpgradeCost = Mathf.RoundToInt(_currentUpgradeCost * upgradeCostMultiplier);

            PlayerPrefs.SetInt("Saved_BasketCapacity", basketMaxCapacity);
            PlayerPrefs.SetInt("Saved_BasketUpgradeCost", _currentUpgradeCost);
            PlayerPrefs.Save();

            OnBasketUpgraded?.Invoke(basketMaxCapacity, _currentUpgradeCost);
            UpdateBasketCounterDisplay();

            // Görev sistemine bildir: 1 sepet upgrade'i yapıldı
            if (QuestManager.Instance != null)
            {
                QuestManager.Instance.NotifyProgress(UpgradeQuestType, 1);
            }
        }
    }

    public bool TryReserveSlot()
    {
        if (IsBasketBusy || IsBasketFull) return false;
        _reservedCount++; 
        return true;
    }

    // Geriye dönük uyumluluk overload'u
    public bool TryAddLaundryToBasket(int cashValue, float dirtinessValue)
    {
        return TryAddLaundryToBasket(cashValue, dirtinessValue, null, null);
    }

    // GERÇEK ÇAMAŞIR OBJESİ VE VERİSİNİ ALAN ANA METOT
    public bool TryAddLaundryToBasket(int cashValue, float dirtinessValue, LaundryData laundryData, GameObject laundryObject)
    {
        if (_currentBasketCount >= basketMaxCapacity) return false;

        if (_reservedCount > 0) _reservedCount--;
        _currentBasketCount++;

        // Obje sahnede duruyorsa sepete girdiği için gizle
        if (laundryObject != null)
        {
            laundryObject.SetActive(false);
        }

        _basketLaundryQueue.Enqueue(new BasketItemEntry(cashValue, dirtinessValue, laundryData, laundryObject));

        UpdateBasketCounterDisplay();
        UpdateBasketVisual();

        MachineFeedback basketFeedback = GetComponent<MachineFeedback>();
        if (basketFeedback != null) basketFeedback.PlayPunchEffect();

        if (_currentBasketCount >= basketMaxCapacity)
        {
            _reservedCount = 0; 
            TriggerGoToMachine();
        }

        return true;
    }

    private void OnMouseEnter() { ShowHighlight(true); }
    private void OnMouseExit() { ShowHighlight(false); }

    private void OnMouseDown()
    {
        if (_currentBasketCount == 0 || IsBasketBusy) return;
        TriggerGoToMachine();
    }

    private void TriggerGoToMachine()
    {
        if (_isMoving || _isUnloading) return;
        if (WashingMachineManager.Instance != null && WashingMachineManager.Instance.IsMachineFull) return;

        _reservedCount = 0;
        if (_currentMoveRoutine != null) StopCoroutine(_currentMoveRoutine);
        _currentMoveRoutine = StartCoroutine(GoToMachineRoutine());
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
        bool isDirectToMachine = SkillTreeManager.Instance != null && 
                                 SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.DirectToMachine) > 0;
        if (isDirectToMachine) return;

        if (_currentBasketCount >= basketMaxCapacity && !_isMoving && !_isUnloading)
        {
            TriggerGoToMachine();
        }
    }

    private IEnumerator GoToMachineRoutine()
    {
        _isMoving = true;

        float basketSpeedBonus = SkillTreeManager.Instance != null 
            ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.BasketSpeed) 
            : 0f;
        float finalMoveSpeed = basketMoveSpeed * (1f + Mathf.Max(0f, basketSpeedBonus));

        while (_currentBasketCount > 0 && WashingMachineManager.Instance != null && !WashingMachineManager.Instance.IsMachineFull)
        {
            WashingMachine activeTargetMachine = WashingMachineManager.Instance.GetAvailableMachine();
            if (activeTargetMachine == null) break;

            Transform targetTransform = activeTargetMachine.MachineTarget;

            while (Vector3.Distance(transform.position, targetTransform.position) > 0.1f)
            {
                transform.position = Vector3.MoveTowards(transform.position, targetTransform.position, finalMoveSpeed * Time.deltaTime);
                yield return null;
            }
            transform.position = targetTransform.position;

            _isUnloading = true;
            Quaternion targetRot = Quaternion.Euler(0f, 0f, dumpRotationAngle);
            while (Quaternion.Angle(transform.rotation, targetRot) > 1f)
            {
                transform.rotation = Quaternion.Lerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
                yield return null;
            }
            transform.rotation = targetRot;

            while (_currentBasketCount > 0 && activeTargetMachine.CanAcceptLaundry)
            {
                int dumpAmount = Mathf.Min(5, _currentBasketCount);
                bool batchAccepted = false;
                Vector3 spawnPos = basketTarget != null ? basketTarget.position : transform.position;

                for (int i = 0; i < dumpAmount; i++)
                {
                    if (_currentBasketCount <= 0 || !activeTargetMachine.CanAcceptLaundry) break;

                    BasketItemEntry item = new BasketItemEntry(5, 2f, null, null);
                    if (_basketLaundryQueue.Count > 0)
                    {
                        item = _basketLaundryQueue.Dequeue();
                    }

                    // TOPLANAN GERÇEK NESNEYİ VE VERİYİ MAKİNEYE TESLİM ET
                    if (activeTargetMachine.TryAddLaundry(item.data, item.cash, item.dirtiness, item.physicalObject))
                    {
                        _currentBasketCount--;
                        UpdateBasketCounterDisplay();
                        UpdateBasketVisual();
                        batchAccepted = true;

                        if (SoundManager.Instance != null) SoundManager.Instance.PlayBasketDumpSound();

                        // Uçuş görsel efekti: Eğer toplanan obje varsa onu, yoksa fallback prefab'ı uçur
                        GameObject visualLaundry = item.physicalObject;
                        if (visualLaundry != null)
                        {
                            visualLaundry.transform.position = spawnPos;
                            visualLaundry.SetActive(true);
                        }
                        else if (laundryPrefab != null)
                        {
                            visualLaundry = Instantiate(laundryPrefab, spawnPos, Quaternion.identity);
                        }

                        if (visualLaundry != null)
                        {
                            SpriteRenderer flyingSr = visualLaundry.GetComponent<SpriteRenderer>();
                            if (flyingSr != null)
                            {
                                flyingSr.sortingLayerName = flyingLaundryLayerName;
                                flyingSr.sortingOrder = 100;
                            }

                            LaundryBomb oldBomb = visualLaundry.GetComponent<LaundryBomb>();
                            if (oldBomb != null) Destroy(oldBomb);

                            BasketLaundryEffect fx = visualLaundry.GetComponent<BasketLaundryEffect>();
                            if (fx == null) fx = visualLaundry.AddComponent<BasketLaundryEffect>();

                            Vector3 randomOffset = new Vector3(UnityEngine.Random.Range(-0.2f, 0.2f), UnityEngine.Random.Range(-0.2f, 0.2f), 0f);
                            Vector3 finalMachinePos = targetTransform.position + randomOffset;
                            float randomArc = UnityEngine.Random.Range(0.6f, 1.4f);
                            float randomDuration = UnityEngine.Random.Range(0.35f, 0.5f);
                            fx.SetupEffect(spawnPos, finalMachinePos, randomDuration, randomArc);
                        }
                    }
                    else
                    {
                        // Makine o an kabul etmediyse eşyayı kuyruğun önüne geri koy
                        if (item.physicalObject != null || item.data != null)
                        {
                            // Kuyruğa geri ekle
                            var tempList = new List<BasketItemEntry>(_basketLaundryQueue);
                            _basketLaundryQueue.Clear();
                            _basketLaundryQueue.Enqueue(item);
                            for (int k = 0; k < tempList.Count; k++) _basketLaundryQueue.Enqueue(tempList[k]);
                        }
                        break;
                    }
                }

                if (batchAccepted) yield return new WaitForSeconds(unloadDelay);
                else break;
            }
        }

        if (_currentBasketCount == 0) _basketLaundryQueue.Clear();

        Quaternion originalRot = Quaternion.identity; 
        while (Quaternion.Angle(transform.rotation, originalRot) > 1f)
        {
            transform.rotation = Quaternion.Lerp(transform.rotation, originalRot, rotationSpeed * Time.deltaTime);
            yield return null;
        }
        transform.rotation = originalRot; 
        _isUnloading = false; 

        while (Vector3.Distance(transform.position, _originalBasketPos) > 0.05f)
        {
            transform.position = Vector3.MoveTowards(transform.position, _originalBasketPos, finalMoveSpeed * Time.deltaTime);
            yield return null;
        }

        transform.position = _originalBasketPos;
        transform.rotation = Quaternion.identity;
        _isMoving = false; 
        _isUnloading = false;
        _reservedCount = 0; 
        _currentMoveRoutine = null;

        UpdateBasketCounterDisplay();
        UpdateBasketVisual();
    }
}