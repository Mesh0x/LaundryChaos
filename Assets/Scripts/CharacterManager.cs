using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class CharacterManager : MonoBehaviour
{
    public static CharacterManager Instance { get; private set; }

    [Header("Oyundaki Karakter Kimlikleri")]
    public List<CharacterTypeData> characterTypes = new List<CharacterTypeData>();

    [Header("1. Doğma Noktası (Gökyüzü Tavanı)")]
    [Tooltip("Karakter satın alındığında TAM OLARAK bu Y koordinatında doğar.")]
    [SerializeField] private float spawnSkyY = 5.5f;

    [Header("2. Düşeceği Zemin Alanı (Yürüme Alanı)")]
    [SerializeField] private float minSpawnX = -2.5f;
    [SerializeField] private float maxSpawnX = 2.5f;
    [SerializeField] private float minSpawnY = -8.2f;
    [SerializeField] private float maxSpawnY = -7.4f;

    [Header("3. Paraşüt Süzülme Ayarları")]
    [Tooltip("Paraşütle iniş süresi (saniye)")]
    [SerializeField] private float dropDuration = 1.6f;
    [Tooltip("İnerken sağa sola salınma miktarı")]
    [SerializeField] private float swayAmount = 0.35f;
    [Tooltip("Salınma hızı (frekansı)")]
    [SerializeField] private float swayFrequency = 7f;

    [Header("4. Paraşüt Yok Olma Ayarları")]
    [Tooltip("Karakter indikten sonra paraşütün yerde kalma süresi")]
    [SerializeField] private float parachuteStayDuration = 1.0f;
    [Tooltip("Paraşütün solarak yok olma süresi")]
    [SerializeField] private float parachuteFadeDuration = 0.6f;

    public static event Action<string, int> OnAnyCharacterCostChanged;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    private void Start()
    {
        ValidateCharacterTypes();
        StartCoroutine(LoadAndSpawnSavedCharactersRoutine());
    }

    // ---------------------------------------------------------------
    // AYNI typeId'ye sahip birden fazla eleman var mı kontrol et
    // ---------------------------------------------------------------
    private void ValidateCharacterTypes()
    {
        if (characterTypes == null) return;

        Dictionary<string, CharacterTypeData> seen = new Dictionary<string, CharacterTypeData>();
        foreach (var data in characterTypes)
        {
            if (data == null) continue;

            string key = (data.typeId ?? "").Trim().ToLowerInvariant();
            if (seen.TryGetValue(key, out CharacterTypeData first))
            {
                string firstPrefab = first.prefab != null ? first.prefab.name : "YOK";
                string thisPrefab = data.prefab != null ? data.prefab.name : "YOK";
                Debug.LogError(
                    $"[CharacterManager] AYNI typeId birden fazla kez tanımlı: '{data.typeId}'\n" +
                    $"  1. asset: {first.name} (prefab: {firstPrefab})\n" +
                    $"  2. asset: {data.name} (prefab: {thisPrefab})\n" +
                    "  Gereksiz olanı Character Types listesinden çıkar.");
            }
            else
            {
                seen.Add(key, data);
            }
        }
    }

    private CharacterTypeData FindTypeData(string typeId)
    {
        if (characterTypes == null || string.IsNullOrWhiteSpace(typeId)) return null;

        return characterTypes.Find(t => t != null &&
            string.Equals(t.typeId?.Trim(), typeId.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public int GetCurrentCost(string typeId)
    {
        CharacterTypeData data = FindTypeData(typeId);
        if (data == null) return 150;

        int count = PlayerPrefs.GetInt($"Count_{data.typeId}", 0);
        float multiplier = data.costMultiplier > 1f ? data.costMultiplier : 1.35f;
        int baseC = data.baseCost > 0 ? data.baseCost : 150;

        return Mathf.RoundToInt(baseC * Mathf.Pow(multiplier, count));
    }

    public void BuyCharacter(string typeId)
    {
        CharacterTypeData data = FindTypeData(typeId);
        if (data == null || GameManager.Instance == null) return;

        int cost = GetCurrentCost(typeId);

        if (GameManager.Instance.SpendCash(cost))
        {
            int count = PlayerPrefs.GetInt($"Count_{data.typeId}", 0);
            PlayerPrefs.SetInt($"Count_{data.typeId}", count + 1);
            PlayerPrefs.Save();

            SpawnCharacterInstance(data, shouldDropFromSky: true);
            OnAnyCharacterCostChanged?.Invoke(data.typeId, GetCurrentCost(data.typeId));
        }
    }

    // ---------------------------------------------------------------
    // PARAŞÜT BULMA
    // ---------------------------------------------------------------
    private Transform FindParachute(GameObject characterObj)
    {
        Parachute p = characterObj.GetComponentInChildren<Parachute>(true);
        if (p != null) return p.transform;

        Transform[] all = characterObj.GetComponentsInChildren<Transform>(true);
        foreach (Transform t in all)
        {
            if (t == characterObj.transform) continue;
            string n = t.name.ToLowerInvariant();
            if (n.Contains("parachute") || n.Contains("parasut") || n.Contains("paraşüt"))
                return t;
        }

        return null;
    }

    // ---------------------------------------------------------------
    // PARAŞÜTÜ KARAKTERDEN AYIR VE MANAGER İLE YOK ET
    // ---------------------------------------------------------------
    private void DetachAndFadeParachute(Transform parachuteTr, Vector3 worldPos)
    {
        if (parachuteTr == null) return;

        parachuteTr.SetParent(null, true);
        parachuteTr.position = worldPos;
        parachuteTr.rotation = Quaternion.Euler(0f, 0f, Random.Range(-15f, 15f));
        parachuteTr.gameObject.SetActive(true);

        Parachute oldScript = parachuteTr.GetComponent<Parachute>();
        if (oldScript != null) oldScript.enabled = false;

        Animator[] animators = parachuteTr.GetComponentsInChildren<Animator>(true);
        foreach (var a in animators)
        {
            if (a != null) a.enabled = false;
        }

        SpriteRenderer[] renderers = parachuteTr.GetComponentsInChildren<SpriteRenderer>(true);
        foreach (var sr in renderers)
        {
            if (sr != null) sr.enabled = true;
        }

        GameObject parachuteObj = parachuteTr.gameObject;

        Destroy(parachuteObj, parachuteStayDuration + parachuteFadeDuration + 0.5f);
        StartCoroutine(ParachuteFadeRoutine(parachuteObj, renderers));
    }

    private IEnumerator ParachuteFadeRoutine(GameObject parachuteObj, SpriteRenderer[] renderers)
    {
        yield return new WaitForSecondsRealtime(parachuteStayDuration);

        if (parachuteObj == null) yield break;

        Color[] startColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            startColors[i] = renderers[i] != null ? renderers[i].color : Color.white;
        }

        float elapsed = 0f;
        while (elapsed < parachuteFadeDuration)
        {
            if (parachuteObj == null) yield break;

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / parachuteFadeDuration);

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Color c = startColors[i];
                c.a = Mathf.Lerp(startColors[i].a, 0f, t);
                renderers[i].color = c;
            }

            yield return null;
        }

        if (parachuteObj != null) Destroy(parachuteObj);
    }

    private void SpawnCharacterInstance(CharacterTypeData data, bool shouldDropFromSky)
    {
        if (data == null || data.prefab == null) return;

        float targetX = Random.Range(minSpawnX, maxSpawnX);
        float targetGroundY = Random.Range(minSpawnY, maxSpawnY);
        Vector3 groundTargetPos = new Vector3(targetX, targetGroundY, 0f);

        Vector3 spawnPos = shouldDropFromSky
            ? new Vector3(targetX, spawnSkyY, 0f)
            : groundTargetPos;

        GameObject obj = Instantiate(data.prefab, spawnPos, Quaternion.identity);
        obj.name = $"{data.typeId}_{Time.time}";

        int dynamicOrder = Mathf.RoundToInt(-targetGroundY * 100);
        SpriteRenderer[] renderers = obj.GetComponentsInChildren<SpriteRenderer>(true);
        if (renderers != null)
        {
            foreach (var sr in renderers)
            {
                sr.enabled = true;
                sr.sortingOrder = dynamicOrder;
            }
        }

        ThrowLaundry thrower = obj.GetComponent<ThrowLaundry>();
        if (thrower != null)
        {
            thrower.typeData = data;
        }

        if (shouldDropFromSky)
        {
            Transform parachuteTr = FindParachute(obj);
            if (parachuteTr == null)
            {
                Debug.LogWarning(
                    $"[CharacterManager] Paraşüt bulunamadı: {obj.name} | " +
                    $"asset: {data.name} | prefab: {data.prefab.name}");
            }

            StartCoroutine(ParachuteDropRoutine(obj, parachuteTr, spawnPos, groundTargetPos, thrower));
        }
        else
        {
            Transform parachuteTr = FindParachute(obj);
            if (parachuteTr != null) parachuteTr.gameObject.SetActive(false);

            if (thrower != null)
            {
                thrower.enabled = true;
                thrower.ResetTimer();
            }
        }
    }

    private IEnumerator ParachuteDropRoutine(GameObject characterObj, Transform parachuteTr, Vector3 skyStartPos, Vector3 groundTargetPos, ThrowLaundry thrower)
    {
        if (characterObj == null) yield break;

        // 1. Scriptleri ve fiziği dondur
        if (thrower != null) thrower.enabled = false;

        MonoBehaviour[] allScripts = characterObj.GetComponentsInChildren<MonoBehaviour>();
        List<MonoBehaviour> disabledScripts = new List<MonoBehaviour>();
        foreach (var s in allScripts)
        {
            if (s == null || !s.enabled || s == thrower) continue;

            // Paraşüt ve altındakilere dokunma
            if (parachuteTr != null && s.transform.IsChildOf(parachuteTr)) continue;

            s.enabled = false;
            disabledScripts.Add(s);
        }

        Rigidbody2D rb = characterObj.GetComponent<Rigidbody2D>();
        bool wasSimulated = false;
        if (rb != null)
        {
            wasSimulated = rb.simulated;
            rb.simulated = false;
            rb.linearVelocity = Vector2.zero;
        }

        if (parachuteTr != null) parachuteTr.gameObject.SetActive(true);

        characterObj.transform.position = skyStartPos;

        // 2. Paraşütle salınarak süzülme
        float elapsed = 0f;
        while (elapsed < dropDuration)
        {
            if (characterObj == null) yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dropDuration);

            float currentY = Mathf.Lerp(skyStartPos.y, groundTargetPos.y, t);

            float swayOffset = Mathf.Sin(t * Mathf.PI * swayFrequency) * swayAmount * (1f - t);
            float currentX = Mathf.Lerp(skyStartPos.x, groundTargetPos.x, t) + swayOffset;

            characterObj.transform.position = new Vector3(currentX, currentY, 0f);
            characterObj.transform.rotation = Quaternion.Euler(0f, 0f, -swayOffset * 25f);

            yield return null;
        }

        if (characterObj == null) yield break;

        characterObj.transform.position = groundTargetPos;
        characterObj.transform.rotation = Quaternion.identity;

        // 3. Paraşütü ayır (ses hata verse bile çalışsın diye sesten ÖNCE)
        if (parachuteTr != null)
        {
            DetachAndFadeParachute(parachuteTr, groundTargetPos + new Vector3(0.35f, 0.1f, 0f));
        }

        // Yere temas sesi
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayCharacterLandSound();
        }

        // Ezilme yaylanması (Squash & Stretch)
        Vector3 origScale = characterObj.transform.localScale;
        characterObj.transform.localScale = new Vector3(origScale.x * 1.2f, origScale.y * 0.8f, origScale.z);

        float squashTime = 0.08f;
        float squashElapsed = 0f;
        while (squashElapsed < squashTime)
        {
            if (characterObj == null) yield break;
            squashElapsed += Time.deltaTime;
            characterObj.transform.localScale = Vector3.Lerp(
                new Vector3(origScale.x * 1.2f, origScale.y * 0.8f, origScale.z),
                origScale,
                squashElapsed / squashTime
            );
            yield return null;
        }
        characterObj.transform.localScale = origScale;

        // 4. Scriptleri tekrar aç
        if (rb != null) rb.simulated = wasSimulated;
        foreach (var s in disabledScripts)
        {
            if (s != null) s.enabled = true;
        }

        if (thrower != null)
        {
            thrower.enabled = true;
            thrower.ResetTimer();
        }
    }

    private IEnumerator LoadAndSpawnSavedCharactersRoutine()
    {
        yield return new WaitForSeconds(0.1f);
        if (characterTypes == null) yield break;

        // Aynı typeId iki kez işlenmesin (aynı Count_ kaydı iki kez spawn olmasın)
        HashSet<string> processedTypeIds = new HashSet<string>();

        foreach (var data in characterTypes)
        {
            if (data == null) continue;

            string key = (data.typeId ?? "").Trim().ToLowerInvariant();
            if (!processedTypeIds.Add(key)) continue;

            int count = PlayerPrefs.GetInt($"Count_{data.typeId}", 0);
            for (int i = 0; i < count; i++)
            {
                SpawnCharacterInstance(data, shouldDropFromSky: true);
                yield return new WaitForSeconds(0.15f);
            }

            OnAnyCharacterCostChanged?.Invoke(data.typeId, GetCurrentCost(data.typeId));
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 groundCenter = new Vector3((minSpawnX + maxSpawnX) * 0.5f, (minSpawnY + maxSpawnY) * 0.5f, 0f);
        Vector3 groundSize = new Vector3(Mathf.Abs(maxSpawnX - minSpawnX), Mathf.Abs(maxSpawnY - minSpawnY), 0.1f);
        Gizmos.DrawWireCube(groundCenter, groundSize);

        Gizmos.color = Color.yellow;
        Vector3 skyStart = new Vector3(minSpawnX, spawnSkyY, 0f);
        Vector3 skyEnd = new Vector3(maxSpawnX, spawnSkyY, 0f);
        Gizmos.DrawLine(skyStart, skyEnd);
    }
}