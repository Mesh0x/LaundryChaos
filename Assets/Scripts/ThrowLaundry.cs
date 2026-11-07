using System.Collections;
using UnityEngine;

public class ThrowLaundry : MonoBehaviour
{
    [Header("Karakter Kimliği (Sadece bunu ata, çamaşır ekleme!)")]
    [SerializeField] public CharacterTypeData typeData;

    [Header("Fırlatma Alanı")]
    [SerializeField] private float minDropX = -3f;
    [SerializeField] private float maxDropX = 3f;
    [SerializeField] private float minDropY = -4f;
    [SerializeField] private float maxDropY = -1f;

    [Header("Ayarlar")]
    [SerializeField] private bool autoThrow = true;

    [Header("Altın Çamaşır (Golden Laundry)")]
    [Tooltip("Altın çamaşır prefab'ı")]
    [SerializeField] private GameObject goldenLaundryPrefab;
    [Tooltip("Skill yokken taban altın çamaşır şansı (%0.5 çok nadir)")]
    [SerializeField] private float baseGoldenChance = 0.005f;

    [Header("AirCraft Özel: Paraşütlü İkmal Sandığı")]
    [Tooltip("Uçağın şans tuttuğunda normal çamaşır yerine fırlatacağı paraşütlü sandık prefab'ı")]
    [SerializeField] private GameObject airdropSupplyCratePrefab;
    [Tooltip("İki sandık atışı arasında geçmesi gereken minimum bekleme süresi (saniye)")]
    [SerializeField] private float airdropCooldown = 30f;
    [Tooltip("Skill yokken uçağın taban sandık atma şansı (%1.5 gibi çok nadir)")]
    [SerializeField] private float baseCrateChance = 0.015f;

    [Header("AirCraft Özel: Motor Yağı Damlası")]
    [Tooltip("Uçağın motordan sızdırarak yere dökeceği motor yağı prefab'ı (Kıyafetleri aşırı kirletir)")]
    [SerializeField] private GameObject oilDropPrefab;
    [Tooltip("Skill hiç açılmamışken uçağın taban yağ damlatma şansı")]
    [SerializeField] private float baseOilDropChance = 0.03f; // %3

    [Header("Juice / Squash & Stretch")]
    [Tooltip("Efektin uygulanacağı görsel Transform (boşsa karakterin kendi transform'unu kullanır)")]
    [SerializeField] private Transform visualTransform;
    [SerializeField] private float squashAmount = 0.22f;
    [SerializeField] private float baseSquashDuration = 0.22f;

    private Transform _machineTarget;
    private float _cooldownTimer;
    private float _airdropTimer;
    private float _cachedFinalInterval = 1f;
    private bool _isAirCraftCached = false;
    private CharacterTypeData _lastCachedTypeData;

    private Vector3 _originalScale;
    private Coroutine _squashCoroutine;

    public CharacterTypeData TypeData
    {
        get => typeData;
        set
        {
            typeData = value;
            CacheCharacterTypeInfo();
            ResetTimer();
        }
    }

    private void Awake()
    {
        if (visualTransform == null) visualTransform = transform;
        _originalScale = visualTransform.localScale;
        if (_originalScale.sqrMagnitude < 0.001f) _originalScale = Vector3.one;

        CacheCharacterTypeInfo();
    }

    private void OnEnable()
    {
        CacheCharacterTypeInfo();
        ResetTimer();
        RecalculateThrowInterval();
    }

    private void OnDisable()
    {
        if (_squashCoroutine != null)
        {
            StopCoroutine(_squashCoroutine);
            _squashCoroutine = null;
        }
        if (visualTransform != null) visualTransform.localScale = _originalScale;
    }

    private void Start()
    {
        FindMachineTarget();
        CacheCharacterTypeInfo();
        ResetTimer();
        RecalculateThrowInterval();
    }

    // String tahsisatını (GC Alloc) önlemek için uçak kontrolünü sadece 1 kez önbelleğe alır
    private void CacheCharacterTypeInfo()
    {
        _lastCachedTypeData = typeData;
        if (typeData != null && !string.IsNullOrEmpty(typeData.typeId))
        {
            _isAirCraftCached = typeData.typeId.Trim().ToLowerInvariant().Contains("aircraft");
        }
        else
        {
            _isAirCraftCached = false;
        }
    }

    public void ResetTimer()
    {
        _cooldownTimer = 0f;
        _airdropTimer = 0f;
    }

    private void FindMachineTarget()
    {
        if (WashingMachineManager.Instance != null && WashingMachineManager.Instance.MachineTarget != null)
        {
            _machineTarget = WashingMachineManager.Instance.MachineTarget;
            return;
        }

        GameObject targetObj = GameObject.FindWithTag("MachineTarget");
        if (targetObj != null) _machineTarget = targetObj.transform;
    }

    // Hız hesabını her karede (Update) yapmak yerine sadece gerektiğinde hesaplar
    private void RecalculateThrowInterval()
    {
        if (typeData == null)
        {
            _cachedFinalInterval = 1f;
            return;
        }

        float skillBonus = 0f;
        if (typeData.affectedBySkillTree && SkillTreeManager.Instance != null)
        {
            skillBonus = SkillTreeManager.Instance.GetTotalEffectValue(typeData.speedEffectType);

            if (skillBonus <= 0f && typeData.speedEffectType == SkillData.SkillEffectType.HumanThrowSpeed)
            {
                skillBonus = SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.WorkerThrowSpeed);
            }
        }

        float baseInterval = typeData.baseThrowInterval / (1f + Mathf.Max(0f, skillBonus));

        float frenzySpeedMult = GoldenLaundryManager.Instance != null 
            ? GoldenLaundryManager.Instance.FrenzyThrowSpeedMultiplier 
            : 1f;

        float dirtSpeedMultiplier = FloorDirtManager.Instance != null 
            ? FloorDirtManager.Instance.SpeedDebuffMultiplier 
            : 1f;

        float combinedSpeed = Mathf.Max(0.2f, frenzySpeedMult * dirtSpeedMultiplier);

        _cachedFinalInterval = Mathf.Max(baseInterval / combinedSpeed, 0.04f);
    }

    private void Update()
    {
        _airdropTimer += Time.deltaTime;

        // Manuel test tuşları
        if (Input.GetKeyDown(KeyCode.Space)) ThrowItem(baseSquashDuration);
        
        // G TUŞU: ANINDA ALTIN TİŞÖRT FIRLAT (TEST / HİLE)
        if (Input.GetKeyDown(KeyCode.G))
        {
            SpawnGoldenLaundryManual();
        }

        if (autoThrow && typeData != null)
        {
            if (_lastCachedTypeData != typeData) CacheCharacterTypeInfo();

            _cooldownTimer += Time.deltaTime;

            if (_cooldownTimer >= _cachedFinalInterval)
            {
                _cooldownTimer = 0f;
                // Bir sonraki atış için güncel çarpanları (Frenzy, Dirt, Skill) çek
                RecalculateThrowInterval();

                float dynamicAnimDuration = Mathf.Min(baseSquashDuration, _cachedFinalInterval * 0.85f);
                ThrowItem(dynamicAnimDuration);
            }
        }
    }

    // Object Pool varsa havuzdan çeker, yoksa normal Instantiate yapar
    private GameObject SpawnObject(GameObject prefab, Vector3 pos)
    {
        if (LaundryPool.Instance != null)
        {
            return LaundryPool.Instance.Spawn(prefab, pos);
        }
        return Instantiate(prefab, pos, Quaternion.identity);
    }

    private void ThrowItem(float animDuration)
    {
        if (_machineTarget == null) FindMachineTarget();
        if (_machineTarget == null || typeData == null) return;
        if (GameManager.Instance != null && GameManager.Instance.IsGroundFull) return;

        if (animDuration > 0.04f)
        {
            TriggerThrowJuice(animDuration);
        }

        Vector3 currentPos = transform.position;
        Vector3 targetLandingPos = new Vector3(
            Random.Range(minDropX, maxDropX),
            Random.Range(minDropY, maxDropY),
            0f
        );

        // --- ALTIN ÇAMAŞIR ŞANSI (Çok Nadir: %0.5 + Skill) ---
        if (goldenLaundryPrefab != null)
        {
            float goldenBonus = SkillTreeManager.Instance != null 
                ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.GoldenLaundryChance) 
                : 0f;

            float finalGoldenChance = Mathf.Min(baseGoldenChance + goldenBonus, 0.035f);
            if (Random.value <= finalGoldenChance)
            {
                GameObject goldObj = SpawnObject(goldenLaundryPrefab, currentPos);
                if (goldObj.TryGetComponent<GoldenLaundryItem>(out GoldenLaundryItem goldItem))
                {
                    goldItem.Launch(currentPos, targetLandingPos);
                }
                return;
            }
        }

        // --- AIRCRAFT ÖZEL KONTROLLERİ ---
        if (_isAirCraftCached)
        {
            // 1. Motor Yağı Kontrolü
            if (oilDropPrefab != null)
            {
                float oilSkillBonus = SkillTreeManager.Instance != null 
                    ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.AirCraftOilDropChance) 
                    : 0f;

                float totalOilChance = Mathf.Min(baseOilDropChance + oilSkillBonus, 0.25f);
                if (Random.value <= totalOilChance)
                {
                    GameObject oilObj = SpawnObject(oilDropPrefab, currentPos);
                    if (EnvironmentVisibilityController.Instance != null)
                        EnvironmentVisibilityController.Instance.HideNewObjectRenderer(oilObj);

                    if (oilObj.TryGetComponent<LaundryBomb>(out LaundryBomb oilBomb))
                    {
                        oilBomb.enabled = true;
                        oilBomb.SetState(LaundryBomb.LaundryState.Dirty);
                        LaundryData dummyData = typeData.GetRandomLaundry();
                        oilBomb.InitializeThrow(currentPos, targetLandingPos, _machineTarget, dummyData);
                    }
                    return;
                }
            }

            // 2. Paraşütlü Sandık (Airdrop) Kontrolü
            if (airdropSupplyCratePrefab != null && _airdropTimer >= airdropCooldown)
            {
                float crateBonus = SkillTreeManager.Instance != null 
                    ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.AirCraftAirdropChance) 
                    : 0f;

                if (Random.value <= (baseCrateChance + crateBonus))
                {
                    _airdropTimer = 0f;

                    GameObject supplyCrate = SpawnObject(airdropSupplyCratePrefab, currentPos);

                    if (EnvironmentVisibilityController.Instance != null)
                        EnvironmentVisibilityController.Instance.HideNewObjectRenderer(supplyCrate);

                    if (supplyCrate.TryGetComponent<AirdropSupplyCrate>(out AirdropSupplyCrate crateScript))
                    {
                        crateScript.InitializeDrop(currentPos);
                    }

                    return;
                }
            }
        }

        // --- STANDART FIRLATMA SİSTEMİ ---
        LaundryData selectedData = typeData.GetRandomLaundry();
        if (selectedData == null || selectedData.prefab == null) return;

        GameObject newLaundry = SpawnObject(selectedData.prefab, currentPos);

        if (EnvironmentVisibilityController.Instance != null)
            EnvironmentVisibilityController.Instance.HideNewObjectRenderer(newLaundry);

        if (GameManager.Instance != null)
            GameManager.Instance.IncreaseGroundLaundry();

        if (newLaundry.TryGetComponent<LaundryBomb>(out LaundryBomb bomb))
        {
            bomb.enabled = true;
            // Havuzdan dönen çamaşırın kimliğini tekrar 1. Odaya (Dirty) sıfırla
            bomb.SetState(LaundryBomb.LaundryState.Dirty);
            bomb.InitializeThrow(currentPos, targetLandingPos, _machineTarget, selectedData);
        }
    }

    private void SpawnGoldenLaundryManual()
    {
        if (goldenLaundryPrefab == null) return;

        Vector3 targetPos = new Vector3(
            Random.Range(minDropX, maxDropX),
            Random.Range(minDropY, maxDropY),
            0f
        );

        GameObject goldObj = SpawnObject(goldenLaundryPrefab, transform.position);
        if (goldObj.TryGetComponent<GoldenLaundryItem>(out GoldenLaundryItem goldItem))
        {
            goldItem.Launch(transform.position, targetPos);
        }
    }

    private void TriggerThrowJuice(float duration)
    {
        if (visualTransform == null) return;
        if (_squashCoroutine != null) StopCoroutine(_squashCoroutine);
        _squashCoroutine = StartCoroutine(SquashAndStretchRoutine(duration));
    }

    private IEnumerator SquashAndStretchRoutine(float duration)
    {
        float elapsed = 0f;
        float half = duration * 0.5f;

        Vector3 squashScale = new Vector3(
            _originalScale.x * (1f + squashAmount),
            _originalScale.y * (1f - squashAmount),
            _originalScale.z
        );

        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            visualTransform.localScale = Vector3.Lerp(_originalScale, squashScale, elapsed / half);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            visualTransform.localScale = Vector3.Lerp(squashScale, _originalScale, elapsed / half);
            yield return null;
        }

        visualTransform.localScale = _originalScale;
        _squashCoroutine = null;
    }
}