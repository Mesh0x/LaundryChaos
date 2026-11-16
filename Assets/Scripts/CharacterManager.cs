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

    [Header("AirCraft (Uçak) Özel Uçuş Hattı ve Menzili")]
    [SerializeField] private float aircraftFlightY = 4.5f;
    [SerializeField] private float aircraftAltitudeStep = 0.45f;
    [SerializeField] private float aircraftStartX = -8.0f;
    [SerializeField] private float aircraftEndX = 8.0f;
    [SerializeField] private float aircraftSpacingX = 2.2f;

    [Header("3. Paraşüt Süzülme Ayarları")]
    [SerializeField] private float dropDuration = 1.6f;
    [SerializeField] private float swayAmount = 0.35f;
    [SerializeField] private float swayFrequency = 7f;

    [Header("4. Paraşüt Yok Olma Ayarları")]
    [SerializeField] private float parachuteStayDuration = 1.0f;
    [SerializeField] private float parachuteFadeDuration = 0.6f;

    public static event Action<string, int> OnAnyCharacterCostChanged;

    private Dictionary<string, CharacterTypeData> _typeLookup;
    private int _typeLookupCount = -1;
    private readonly Dictionary<CharacterTypeData, string> _countKeys = new Dictionary<CharacterTypeData, string>();
    private ThrowLaundry[] _throwerCache;
    private int _throwerCacheFrame = -1;

    private void EnsureTypeLookup()
    {
        int count = characterTypes != null ? characterTypes.Count : 0;
        if (_typeLookup != null && _typeLookupCount == count) return;

        _typeLookup = new Dictionary<string, CharacterTypeData>(StringComparer.OrdinalIgnoreCase);
        _typeLookupCount = count;
        if (characterTypes == null) return;

        for (int i = 0; i < characterTypes.Count; i++)
        {
            CharacterTypeData d = characterTypes[i];
            if (d == null || d.typeId == null) continue;

            string key = d.typeId.Trim();
            if (!_typeLookup.ContainsKey(key)) _typeLookup.Add(key, d); 
        }
    }

    private string GetCountKey(CharacterTypeData data)
    {
        if (!_countKeys.TryGetValue(data, out string key))
        {
            key = "Count_" + data.typeId;
            _countKeys[data] = key;
        }
        return key;
    }

    private ThrowLaundry[] GetAllThrowers()
    {
        if (_throwerCache == null || _throwerCacheFrame != Time.frameCount)
        {
            _throwerCache = FindObjectsByType<ThrowLaundry>(FindObjectsSortMode.None);
            _throwerCacheFrame = Time.frameCount;
        }
        return _throwerCache;
    }

    public float AircraftFlightY => aircraftFlightY;
    public float AircraftStartX => aircraftStartX;
    public float AircraftEndX => aircraftEndX;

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

    public CharacterTypeData FindTypeData(string typeId)
    {
        if (characterTypes == null || string.IsNullOrWhiteSpace(typeId)) return null;

        EnsureTypeLookup();
        _typeLookup.TryGetValue(typeId.Trim(), out CharacterTypeData found);
        return found;
    }

    public int GetCurrentCost(string typeId)
    {
        CharacterTypeData data = FindTypeData(typeId);
        if (data == null) return 150;

        int count = PlayerPrefs.GetInt(GetCountKey(data), 0);

        // Kural: Sadece normal karakterin ("Worker") ilk alışı ücretsizdir
        if (count == 0 && string.Equals(data.typeId?.Trim(), "Worker", StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        float multiplier = data.costMultiplier > 1f ? data.costMultiplier : 1.35f;
        int baseC = data.baseCost > 0 ? data.baseCost : 150;

        return Mathf.RoundToInt(baseC * Mathf.Pow(multiplier, count));
    }

    public int GetMaxLimit(string typeId)
    {
        CharacterTypeData data = FindTypeData(typeId);
        if (data == null) return 0;
        return data.maxPurchaseLimit;
    }

    public int GetBoughtCount(string typeId)
    {
        CharacterTypeData data = FindTypeData(typeId);
        if (data == null) return 0;
        return PlayerPrefs.GetInt(GetCountKey(data), 0);
    }

    public bool CanBuyCharacter(string typeId)
    {
        CharacterTypeData data = FindTypeData(typeId);
        if (data == null) return false;

        int boughtCount = GetBoughtCount(typeId);
        if (data.maxPurchaseLimit > 0 && boughtCount >= data.maxPurchaseLimit)
        {
            return false;
        }

        return true;
    }

    public int GetLiveCharacterCount(string typeId)
    {
        if (string.IsNullOrWhiteSpace(typeId)) return 0;

        int count = 0;
        ThrowLaundry[] allThrowers = GetAllThrowers();

        for (int i = 0; i < allThrowers.Length; i++)
        {
            if (allThrowers[i] != null && allThrowers[i].typeData != null && 
                string.Equals(allThrowers[i].typeData.typeId?.Trim(), typeId.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                count++;
            }
        }

        return count;
    }

    public Dictionary<string, int> GetAllCharacterCounts()
    {
        Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        ThrowLaundry[] allThrowers = GetAllThrowers();

        for (int i = 0; i < allThrowers.Length; i++)
        {
            if (allThrowers[i] != null && allThrowers[i].typeData != null && !string.IsNullOrEmpty(allThrowers[i].typeData.typeId))
            {
                string id = allThrowers[i].typeData.typeId.Trim();
                if (counts.ContainsKey(id))
                    counts[id]++;
                else
                    counts[id] = 1;
            }
        }

        return counts;
    }

    private Transform FindParachute(GameObject characterObj)
    {
        Parachute p = characterObj.GetComponentInChildren<Parachute>(true);
        if (p != null) return p.transform;

        Transform[] all = characterObj.GetComponentsInChildren<Transform>(true);
        foreach (Transform t in all)
        {
            if (t == characterObj.transform) continue;
            string n = t.name;
            if (n.IndexOf("parachute", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("parasut", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("paraşüt", StringComparison.OrdinalIgnoreCase) >= 0)
                return t;
        }

        return null;
    }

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

        bool isAirCraft = !string.IsNullOrEmpty(data.typeId) && 
                          data.typeId.IndexOf("aircraft", StringComparison.OrdinalIgnoreCase) >= 0;

        if (isAirCraft)
        {
            int existingAirCraftCount = GetLiveCharacterCount("AirCraft");
            float laneDirection = (existingAirCraftCount % 2 == 0) ? 1f : -1f;
            int layerIndex = (existingAirCraftCount + 1) / 2;
            float finalFlightY = aircraftFlightY + (layerIndex * aircraftAltitudeStep * laneDirection);

            float finalStartX = aircraftStartX - (existingAirCraftCount * aircraftSpacingX);

            Vector3 airCraftPos = new Vector3(finalStartX, finalFlightY, 0f);
            GameObject airCraftObj = Instantiate(data.prefab, airCraftPos, Quaternion.identity);
            _throwerCacheFrame = -1; 
            airCraftObj.name = $"{data.typeId}_{Time.time}";

            SpriteRenderer[] airRenderers = airCraftObj.GetComponentsInChildren<SpriteRenderer>(true);
            if (airRenderers != null)
            {
                int orderOffset = Mathf.RoundToInt(-finalFlightY * 10);
                foreach (var sr in airRenderers)
                {
                    sr.enabled = true;
                    sr.sortingOrder = 150 + orderOffset;
                }
            }

            ThrowLaundry airThrower = airCraftObj.GetComponent<ThrowLaundry>();
            if (airThrower != null)
            {
                airThrower.typeData = data;
                airThrower.enabled = true;
                airThrower.ResetTimer();
            }

            Transform airParachute = FindParachute(airCraftObj);
            if (airParachute != null) airParachute.gameObject.SetActive(false);

            return;
        }

        float targetX = Random.Range(minSpawnX, maxSpawnX);
        float targetGroundY = Random.Range(minSpawnY, maxSpawnY);
        Vector3 groundTargetPos = new Vector3(targetX, targetGroundY, 0f);

        Vector3 spawnPos = shouldDropFromSky
            ? new Vector3(targetX, spawnSkyY, 0f)
            : groundTargetPos;

        GameObject obj = Instantiate(data.prefab, spawnPos, Quaternion.identity);
        _throwerCacheFrame = -1;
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

        if (thrower != null) thrower.enabled = false;

        MonoBehaviour[] allScripts = characterObj.GetComponentsInChildren<MonoBehaviour>();
        List<MonoBehaviour> disabledScripts = new List<MonoBehaviour>();
        foreach (var s in allScripts)
        {
            if (s == null || !s.enabled || s == thrower) continue;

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

        if (parachuteTr != null)
        {
            DetachAndFadeParachute(parachuteTr, groundTargetPos + new Vector3(0.35f, 0.1f, 0f));
        }

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayCharacterLandSound();
        }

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

    public void BuyCharacter(string typeId)
    {
        CharacterTypeData data = FindTypeData(typeId);
        if (data == null || GameManager.Instance == null) return;

        if (!CanBuyCharacter(typeId))
        {
            Debug.LogWarning($"[CharacterManager] {typeId} için maksimum satın alma sınırına ulaşıldı!");
            return;
        }

        int cost = GetCurrentCost(typeId);
        bool paid = cost <= 0 || GameManager.Instance.SpendCash(cost);

        if (paid)
        {
            int count = PlayerPrefs.GetInt(GetCountKey(data), 0);
            PlayerPrefs.SetInt(GetCountKey(data), count + 1);
            PlayerPrefs.Save();

            UnlockCharacterLaundriesIfSpecial(data);

            SpawnCharacterInstance(data, shouldDropFromSky: true);
            OnAnyCharacterCostChanged?.Invoke(data.typeId, GetCurrentCost(data.typeId));
            
            if (QuestManager.Instance != null)
            {
                QuestManager.Instance.NotifyProgress(QuestObjectiveType.HireWorker, 1);

                string id = (data.typeId ?? "").Trim();
                if (string.Equals(id, "Girl", StringComparison.OrdinalIgnoreCase))
                    QuestManager.Instance.NotifyProgress(QuestObjectiveType.HireGirl, 1);
                else if (string.Equals(id, "Baby", StringComparison.OrdinalIgnoreCase))
                    QuestManager.Instance.NotifyProgress(QuestObjectiveType.HireBaby, 1);
                else if (string.Equals(id, "Tiger", StringComparison.OrdinalIgnoreCase))
                    QuestManager.Instance.NotifyProgress(QuestObjectiveType.HireTiger, 1);
                else if (string.Equals(id, "AirCraft", StringComparison.OrdinalIgnoreCase))
                    QuestManager.Instance.NotifyProgress(QuestObjectiveType.BuyAircraft, 1);
            }
        }
    }

    private bool UnlockCharacterLaundriesIfSpecial(CharacterTypeData data, bool refreshUI = true)
    {
        if (data == null || data.laundryPool == null) return false;

        string id = (data.typeId ?? "").Trim().ToLowerInvariant();
        bool isSpecial = id.Contains("girl") || id.Contains("baby") || id.Contains("tiger") || id.Contains("oldman");

        if (isSpecial)
        {
            bool anyUnlocked = false;
            for (int i = 0; i < data.laundryPool.Count; i++)
            {
                LaundryData laundry = data.laundryPool[i];
                if (laundry != null && !laundry.isUnlocked)
                {
                    laundry.isUnlocked = true;
                    anyUnlocked = true;
                }
            }

            if (anyUnlocked && refreshUI && SkillTreeGraphBuilder1.Instance != null)
            {
                SkillTreeGraphBuilder1.Instance.RefreshAll();
            }

            return anyUnlocked;
        }

        return false;
    }

    private IEnumerator LoadAndSpawnSavedCharactersRoutine()
    {
        yield return new WaitForSeconds(0.5f);
        if (characterTypes == null) yield break;

        HashSet<string> processedTypeIds = new HashSet<string>();
        bool needsUIRefresh = false;

        WaitForSeconds singleDropWait = new WaitForSeconds(0.4f);

        foreach (var data in characterTypes)
        {
            if (data == null) continue;

            string key = (data.typeId ?? "").Trim().ToLowerInvariant();
            if (!processedTypeIds.Add(key)) continue;

            int count = PlayerPrefs.GetInt(GetCountKey(data), 0);

            if (count > 0)
            {
                if (UnlockCharacterLaundriesIfSpecial(data, false)) needsUIRefresh = true;
            }

            for (int i = 0; i < count; i++)
            {
                SpawnCharacterInstance(data, shouldDropFromSky: true);
                yield return singleDropWait;
            }

            OnAnyCharacterCostChanged?.Invoke(data.typeId, GetCurrentCost(data.typeId));
            yield return new WaitForSeconds(0.2f);
        }

        if (needsUIRefresh && SkillTreeGraphBuilder1.Instance != null)
        {
            SkillTreeGraphBuilder1.Instance.RefreshAll();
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

        Gizmos.color = Color.magenta;
        Gizmos.DrawLine(new Vector3(aircraftStartX, aircraftFlightY, 0f), new Vector3(aircraftEndX, aircraftFlightY, 0f));
    }
}