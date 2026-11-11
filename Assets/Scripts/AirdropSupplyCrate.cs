using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AirdropSupplyCrate : MonoBehaviour
{
    [Header("0. Hedef Zemin İniş Alanı (Düşeceği Yer)")]
    [Tooltip("Sandığın inebileceği en sol X")]
    [SerializeField] private float minLandingX = -2.5f;
    [Tooltip("Sandığın inebileceği en sağ X")]
    [SerializeField] private float maxLandingX = 2.5f;
    [Tooltip("Sandığın inebileceği en alt zemin Y")]
    [SerializeField] private float minLandingY = -4.0f;
    [Tooltip("Sandığın inebileceği en üst zemin Y")]
    [SerializeField] private float maxLandingY = -1.5f;

    [Header("1. İniş ve Salınma Ayarları")]
    [Tooltip("Sandığın havadan yere iniş süresi (saniye)")]
    [SerializeField] private float fallDuration = 2.8f;
    [Tooltip("İnerken sağa-sola salınma miktarı")]
    [SerializeField] private float swayAmount = 0.45f;
    [Tooltip("Salınma frekansı")]
    [SerializeField] private float swayFrequency = 4f;

    [Header("2. Paraşüt Referansı")]
    [Tooltip("Sandığın üstündeki paraşüt nesnesi")]
    [SerializeField] private GameObject parachuteObj;

    [Header("3. Açılma / Tıklanma Ödülleri")]
    [SerializeField] private int minLaundries = 3;
    [SerializeField] private int maxLaundries = 6;
    [SerializeField] private int minBonusCash = 50;
    [SerializeField] private int maxBonusCash = 150;
    [SerializeField] private int minBonusDetergent = 5;
    [SerializeField] private int maxBonusDetergent = 15;

    [Header("4. Çamaşır Havuzu (İçinden Çıkacak Eşyalar)")]
    [SerializeField] private List<LaundryData> possibleLaundries = new List<LaundryData>();

    [Header("5. Görsel Efekt & Juice")]
    [SerializeField] private Sprite openedCrateSprite;
    [SerializeField] private SpriteRenderer crateRenderer;
    [SerializeField] private GameObject openVfxPrefab;

    [Header("6. Otomatik Yok Olma")]
    [Tooltip("Yere düştükten sonra toplanmazsa kaç saniye sonra yok olsun")]
    [SerializeField] private float autoDisappearDelay = 10f;
    [Tooltip("Yok olurken fade süresi (saniye)")]
    [SerializeField] private float fadeOutDuration = 0.5f;

    private bool _isLanded = false;
    private bool _isOpened = false;
    private Coroutine _descentCoroutine;
    private Coroutine _autoDisappearCoroutine;

    private void Awake()
    {
        if (crateRenderer == null) crateRenderer = GetComponentInChildren<SpriteRenderer>();

        if (GetComponent<Collider2D>() == null)
        {
            BoxCollider2D col = gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
        }

        // Eğer prefabta Rigidbody2D varsa iniş sırasında fizik müdahale etmesin
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.simulated = false;
        }
    }

    private void Start()
    {
        // Eğer dışarıdan InitializeDrop çağrılmadıysa bile doğduğu gibi otomatik insin!
        if (_descentCoroutine == null && !_isLanded)
        {
            InitializeDrop(transform.position);
        }
    }

    public void InitializeDrop(Vector3 spawnPos)
    {
        float targetX = Random.Range(minLandingX, maxLandingX);
        float targetGroundY = Random.Range(minLandingY, maxLandingY);
        Vector3 targetGround = new Vector3(targetX, targetGroundY, 0f);

        InitializeDrop(spawnPos, targetGround);
    }

    public void InitializeDrop(Vector3 spawnPos, Vector3 groundTarget)
    {
        transform.position = spawnPos;
        _isLanded = false;
        _isOpened = false;

        if (parachuteObj != null) parachuteObj.SetActive(true);

        if (_descentCoroutine != null) StopCoroutine(_descentCoroutine);
        _descentCoroutine = StartCoroutine(ParachuteDescentRoutine(spawnPos, groundTarget));
    }

    private IEnumerator ParachuteDescentRoutine(Vector3 startPos, Vector3 targetPos)
    {
        float elapsed = 0f;

        while (elapsed < fallDuration)
        {
            if (_isOpened) yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fallDuration);

            // Dikey iniş
            float currentY = Mathf.Lerp(startPos.y, targetPos.y, t);

            // Sağa-sola salınım
            float sway = Mathf.Sin(t * Mathf.PI * swayFrequency) * swayAmount * (1f - (t * 0.4f));
            float currentX = Mathf.Lerp(startPos.x, targetPos.x, t) + sway;

            transform.position = new Vector3(currentX, currentY, 0f);
            transform.rotation = Quaternion.Euler(0f, 0f, -sway * 18f);

            yield return null;
        }

        transform.position = targetPos;
        transform.rotation = Quaternion.identity;
        _isLanded = true;
        _descentCoroutine = null;

        if (parachuteObj != null)
        {
            parachuteObj.transform.SetParent(null);
            Destroy(parachuteObj, 1.0f);
        }

        StartCoroutine(LandSquashRoutine());

        // Otomatik yok olma sayacını başlat
        if (_autoDisappearCoroutine != null) StopCoroutine(_autoDisappearCoroutine);
        _autoDisappearCoroutine = StartCoroutine(AutoDisappearRoutine());
    }

    private IEnumerator LandSquashRoutine()
    {
        Vector3 orig = transform.localScale;
        transform.localScale = new Vector3(orig.x * 1.25f, orig.y * 0.75f, orig.z);
        yield return new WaitForSeconds(0.08f);
        transform.localScale = orig;
    }

    private IEnumerator AutoDisappearRoutine()
    {
        yield return new WaitForSeconds(autoDisappearDelay);

        // Bu süre içinde açıldıysa hiçbir şey yapma
        if (_isOpened) yield break;

        // Fade sırasında tıklanamaz olsun
        _isOpened = true;

        // Tüm child sprite'ları fade et (varsa)
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
        Color[] startColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            startColors[i] = renderers[i].color;

        float elapsed = 0f;
        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeOutDuration);

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Color c = startColors[i];
                c.a = Mathf.Lerp(startColors[i].a, 0f, t);
                renderers[i].color = c;
            }

            yield return null;
        }

        _autoDisappearCoroutine = null;
        Destroy(gameObject);
    }

    private void OnMouseDown()
    {
        if (_isOpened) return;
        OpenCrate();
    }

    public void OpenCrate()
    {
        if (_isOpened) return;
        _isOpened = true;

        if (_descentCoroutine != null)
        {
            StopCoroutine(_descentCoroutine);
            _descentCoroutine = null;
        }

        if (_autoDisappearCoroutine != null)
        {
            StopCoroutine(_autoDisappearCoroutine);
            _autoDisappearCoroutine = null;
        }

        if (openVfxPrefab != null)
        {
            Instantiate(openVfxPrefab, transform.position, Quaternion.identity);
        }

        if (openedCrateSprite != null && crateRenderer != null)
        {
            crateRenderer.sprite = openedCrateSprite;
        }

        int cashReward = Random.Range(minBonusCash, maxBonusCash + 1);
        int detergentReward = Random.Range(minBonusDetergent, maxBonusDetergent + 1);

        if (GameManager.Instance != null)
        {
            /*GameManager.Instance.AddCash(cashReward);
            GameManager.Instance.AddDetergent(detergentReward);
        
        */}

        SpawnBurstLaundries();
        StartCoroutine(OpenAndDestroyRoutine());
    }

    private void SpawnBurstLaundries()
    {
        int laundryCount = Random.Range(minLaundries, maxLaundries + 1);

        Transform machineTarget = null;
        if (WashingMachineManager.Instance != null)
            machineTarget = WashingMachineManager.Instance.MachineTarget;

        for (int i = 0; i < laundryCount; i++)
        {
            LaundryData chosenData = GetRandomLaundry();
            if (chosenData == null || chosenData.prefab == null) continue;

            Vector3 scatterOffset = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(-0.8f, 0.8f), 0f);
            Vector3 finalGroundPos = transform.position + scatterOffset;

            GameObject item = Instantiate(chosenData.prefab, transform.position, Quaternion.identity);

            if (item.TryGetComponent<LaundryBomb>(out LaundryBomb bomb))
            {
                bomb.InitializeThrow(transform.position, finalGroundPos, machineTarget, chosenData);
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.IncreaseGroundLaundry();
            }
        }
    }

    private LaundryData GetRandomLaundry()
    {
        if (possibleLaundries != null && possibleLaundries.Count > 0)
        {
            return possibleLaundries[Random.Range(0, possibleLaundries.Count)];
        }

        ThrowLaundry anyThrower = FindFirstObjectByType<ThrowLaundry>();
        if (anyThrower != null && anyThrower.TypeData != null)
        {
            return anyThrower.TypeData.GetRandomLaundry();
        }

        return null;
    }

    private IEnumerator OpenAndDestroyRoutine()
    {
        Vector3 startScale = transform.localScale;
        float elapsed = 0f;
        float duration = 0.25f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            transform.localScale = Vector3.Lerp(startScale, startScale * 1.3f, t);
            if (crateRenderer != null)
            {
                Color c = crateRenderer.color;
                c.a = 1f - t;
                crateRenderer.color = c;
            }
            yield return null;
        }

        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 center = new Vector3((minLandingX + maxLandingX) * 0.5f, (minLandingY + maxLandingY) * 0.5f, 0f);
        Vector3 size = new Vector3(Mathf.Abs(maxLandingX - minLandingX), Mathf.Abs(maxLandingY - minLandingY), 0.1f);
        Gizmos.DrawWireCube(center, size);
    }
}
