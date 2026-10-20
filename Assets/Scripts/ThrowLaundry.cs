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
    private Vector3 _originalScale;
    private Coroutine _squashCoroutine;

    public CharacterTypeData TypeData
    {
        get => typeData;
        set
        {
            typeData = value;
            ResetTimer();
        }
    }

    private void Awake()
    {
        if (visualTransform == null) visualTransform = transform;
        _originalScale = visualTransform.localScale;
        if (_originalScale.sqrMagnitude < 0.001f) _originalScale = Vector3.one;
    }

    private void OnEnable()
    {
        ResetTimer();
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
        ResetTimer();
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
            _cooldownTimer += Time.deltaTime;

            float skillBonus = 0f;
            if (typeData.affectedBySkillTree && SkillTreeManager.Instance != null)
            {
                skillBonus = SkillTreeManager.Instance.GetTotalEffectValue(typeData.speedEffectType);

                if (skillBonus <= 0f && typeData.speedEffectType == SkillData.SkillEffectType.HumanThrowSpeed)
                {
                    skillBonus = SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.WorkerThrowSpeed);
                }
            }

            // Normal hız hesabı
            float baseInterval = typeData.baseThrowInterval / (1f + Mathf.Max(0f, skillBonus));

            // FRENZY KONTROLÜ: Frenzy esnasında işçiler 2.5x daha hızlı atar!
            float frenzySpeedMult = GoldenLaundryManager.Instance != null 
                ? GoldenLaundryManager.Instance.FrenzyThrowSpeedMultiplier 
                : 1f;

            // ZEMİN KİRLİLİĞİ (DIRT DEBUFF): Zemin kirlendikçe fırlatma hızı yavaşlar
            float dirtSpeedMultiplier = FloorDirtManager.Instance != null 
                ? FloorDirtManager.Instance.SpeedDebuffMultiplier 
                : 1f;

            // Hız çarpanlarını birleştir (Frenzy hızlandırır, Kirlilik yavaşlatır)
            float combinedSpeed = Mathf.Max(0.2f, frenzySpeedMult * dirtSpeedMultiplier);

            float finalInterval = baseInterval / combinedSpeed;
            finalInterval = Mathf.Max(finalInterval, 0.04f);

            if (_cooldownTimer >= finalInterval)
            {
                _cooldownTimer = 0f;
                float dynamicAnimDuration = Mathf.Min(baseSquashDuration, finalInterval * 0.85f);
                ThrowItem(dynamicAnimDuration);
            }
        }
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

        float randomX = Random.Range(minDropX, maxDropX);
        float randomY = Random.Range(minDropY, maxDropY);
        Vector3 targetLandingPos = new Vector3(randomX, randomY, 0f);

        // --- ALTIN ÇAMAŞIR ŞANSI (Çok Nadir: %0.5 + Skill) ---
        if (goldenLaundryPrefab != null)
        {
            float goldenBonus = 0f;
            if (SkillTreeManager.Instance != null)
            {
                goldenBonus = SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.GoldenLaundryChance);
            }

            float finalGoldenChance = Mathf.Min(baseGoldenChance + goldenBonus, 0.035f); // Max %3.5 tavan
            if (Random.value <= finalGoldenChance)
            {
                GameObject goldObj = Instantiate(goldenLaundryPrefab, transform.position, Quaternion.identity);
                if (goldObj.TryGetComponent<GoldenLaundryItem>(out GoldenLaundryItem goldItem))
                {
                    goldItem.Launch(transform.position, targetLandingPos);
                }
                return;
            }
        }

        bool isAirCraft = !string.IsNullOrEmpty(typeData.typeId) &&
                          typeData.typeId.Trim().ToLowerInvariant().Contains("aircraft");

        // --- AIRCRAFT ÖZEL KONTROLLERİ ---
        if (isAirCraft)
        {
            // 1. Motor Yağı Kontrolü
            if (oilDropPrefab != null)
            {
                float oilSkillBonus = 0f;
                if (SkillTreeManager.Instance != null)
                {
                    oilSkillBonus = SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.AirCraftOilDropChance);
                }

                float totalOilChance = Mathf.Min(baseOilDropChance + oilSkillBonus, 0.25f);
                if (Random.value <= totalOilChance)
                {
                    GameObject oilObj = Instantiate(oilDropPrefab, transform.position, Quaternion.identity);
                    if (EnvironmentVisibilityController.Instance != null)
                        EnvironmentVisibilityController.Instance.HideNewObjectRenderer(oilObj);

                    if (oilObj.TryGetComponent<LaundryBomb>(out LaundryBomb oilBomb))
                    {
                        LaundryData dummyData = typeData.GetRandomLaundry();
                        oilBomb.InitializeThrow(transform.position, targetLandingPos, _machineTarget, dummyData);
                    }
                    return;
                }
            }

            // 2. Paraşütlü Sandık (Airdrop) Kontrolü
            if (airdropSupplyCratePrefab != null && _airdropTimer >= airdropCooldown)
            {
                float crateBonus = 0f;
                if (SkillTreeManager.Instance != null)
                {
                    crateBonus = SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.AirCraftAirdropChance);
                }

                float totalCrateChance = baseCrateChance + crateBonus;

                if (Random.value <= totalCrateChance)
                {
                    _airdropTimer = 0f;

                    GameObject supplyCrate = Instantiate(airdropSupplyCratePrefab, transform.position, Quaternion.identity);

                    if (EnvironmentVisibilityController.Instance != null)
                        EnvironmentVisibilityController.Instance.HideNewObjectRenderer(supplyCrate);

                    if (supplyCrate.TryGetComponent<AirdropSupplyCrate>(out AirdropSupplyCrate crateScript))
                    {
                        crateScript.InitializeDrop(transform.position);
                    }

                    return;
                }
            }
        }

        // --- STANDART FIRLATMA SİSTEMİ ---
        LaundryData selectedData = typeData.GetRandomLaundry();
        if (selectedData == null || selectedData.prefab == null) return;

        GameObject newLaundry = Instantiate(selectedData.prefab, transform.position, Quaternion.identity);

        if (EnvironmentVisibilityController.Instance != null)
            EnvironmentVisibilityController.Instance.HideNewObjectRenderer(newLaundry);

        if (GameManager.Instance != null)
            GameManager.Instance.IncreaseGroundLaundry();

        if (newLaundry.TryGetComponent<LaundryBomb>(out LaundryBomb bomb))
        {
            bomb.InitializeThrow(transform.position, targetLandingPos, _machineTarget, selectedData);
        }
    }

    private void SpawnGoldenLaundryManual()
    {
        if (goldenLaundryPrefab == null) return;

        float randomX = Random.Range(minDropX, maxDropX);
        float randomY = Random.Range(minDropY, maxDropY);
        Vector3 targetPos = new Vector3(randomX, randomY, 0f);

        GameObject goldObj = Instantiate(goldenLaundryPrefab, transform.position, Quaternion.identity);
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

        Vector3 stretchScale = new Vector3(
            _originalScale.x * (1f - squashAmount * 0.8f),
            _originalScale.y * (1f + squashAmount * 0.8f),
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