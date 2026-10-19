using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DirtyLaundryFabricator : MonoBehaviour
{
    public static DirtyLaundryFabricator Instance { get; private set; }

    [Header("Görsel & Obje Durumu")]
    [SerializeField] private GameObject fabricatorVisualObject; // Kilitliyken kapalı tutulacak ana görsel/obje
    [SerializeField] private Transform visualTransform;         // Squash-stretch uygulanacak transform
    [SerializeField] private Transform throwPoint;              // Çamaşırın fırlayacağı baca/boru noktası

    [Header("Fırlatılacak Çamaşır Prefab & Verileri")]
    [SerializeField] private GameObject laundryBombPrefab;
    [SerializeField] private List<LaundryData> possibleLaundryPool = new List<LaundryData>();

    [Header("Taban Denge Ayarları")]
    [Tooltip("Taban fırlatma aralığı (Saniye). Skill ile hızlanır.")]
    [SerializeField] private float baseInterval = 3.5f;
    [Tooltip("Taban fırlatma kirliliği.")]
    [SerializeField] private float baseDirtiness = 8.0f;

    [Header("Atış Fiziği & Yere İniş Alanı")]
    [SerializeField] private Vector2 targetGroundMin = new Vector2(-4f, -4f);
    [SerializeField] private Vector2 targetGroundMax = new Vector2(4f, -1f);

    private float _timer = 0f;
    private bool _isUnlocked = false;
    private Vector3 _origScale;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (visualTransform != null) _origScale = visualTransform.localScale;
        else _origScale = transform.localScale;

        if (throwPoint == null) throwPoint = transform;
    }

    private void Start()
    {
        CheckUnlockState();
    }

    private void Update()
    {
        // Kilit kontrolünü periyodik takip et
        if (!_isUnlocked)
        {
            CheckUnlockState();
            return;
        }

        // Zemin kapasitesi dolduysa üretimi durdur
        // Doğru kullanım:
if (GameManager.Instance != null && GameManager.Instance.IsGroundFull)
{
    return;
}

        float speedMultiplier = 1f;
        if (SkillTreeManager.Instance != null)
        {
            speedMultiplier += SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.FabricatorInterval);
        }

        float finalInterval = Mathf.Max(0.25f, baseInterval / speedMultiplier);

        _timer += Time.deltaTime;
        if (_timer >= finalInterval)
        {
            _timer = 0f;
            ProduceAndEjectLaundry();
        }
    }

    public void CheckUnlockState()
    {
        bool unlocked = false;

        // 1. Skill Tree'den kilit kontrolü
        if (SkillTreeManager.Instance != null)
        {
            unlocked = SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.DirtyLaundryFabricator) > 0;
        }

        // 2. Varsa PlayerPrefs üzerinden market kontrolü (SecondMachine ile aynı mantık)
        if (PlayerPrefs.GetInt("Bought_Fabricator", 0) == 1)
        {
            unlocked = true;
        }

        _isUnlocked = unlocked;

        if (fabricatorVisualObject != null)
        {
            fabricatorVisualObject.SetActive(_isUnlocked);
        }
        else
        {
            gameObject.SetActive(_isUnlocked);
        }
    }

    private void ProduceAndEjectLaundry()
    {
        if (laundryBombPrefab == null) return;

        // 1. Rastgele çamaşır türü seç
        LaundryData selectedData = null;
        if (possibleLaundryPool.Count > 0)
        {
            selectedData = possibleLaundryPool[Random.Range(0, possibleLaundryPool.Count)];
        }

        // 2. Fırlatma hedefi belirle
        Vector3 randomTarget = new Vector3(
            Random.Range(targetGroundMin.x, targetGroundMax.x),
            Random.Range(targetGroundMin.y, targetGroundMax.y),
            0f
        );

        // 3. Kirlilik hesapla (Taban + Skill Değeri)
        float extraDirt = SkillTreeManager.Instance != null 
            ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.FabricatorDirtiness) 
            : 0f;
        float totalDirt = baseDirtiness + extraDirt;

        // 4. Objeyi fırlat
        GameObject laundryObj = Instantiate(laundryBombPrefab, throwPoint.position, Quaternion.identity);
        if (laundryObj.TryGetComponent<LaundryBomb>(out var bomb))
        {
            bomb.InitializeThrow(throwPoint.position, randomTarget, null, selectedData);
            bomb.ApplyExternalDirtiness(totalDirt);
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.IncreaseGroundLaundry();
        }

        // Fırlatma Squash & Stretch efekti
        StartCoroutine(PunchProduceJuice());
    }

    private IEnumerator PunchProduceJuice()
    {
        Transform targetTr = visualTransform != null ? visualTransform : transform;
        float duration = 0.14f;
        float elapsed = 0f;

        Vector3 squash = new Vector3(_origScale.x * 1.2f, _origScale.y * 0.82f, _origScale.z);

        while (elapsed < duration * 0.5f)
        {
            elapsed += Time.deltaTime;
            targetTr.localScale = Vector3.Lerp(_origScale, squash, elapsed / (duration * 0.5f));
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < duration * 0.5f)
        {
            elapsed += Time.deltaTime;
            targetTr.localScale = Vector3.Lerp(squash, _origScale, elapsed / (duration * 0.5f));
            yield return null;
        }

        targetTr.localScale = _origScale;
    }
}