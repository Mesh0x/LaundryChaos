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

    public static event Action<string, int> OnAnyCharacterCostChanged;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    private void Start()
    {
        StartCoroutine(LoadAndSpawnSavedCharactersRoutine());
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
            StartCoroutine(ParachuteDropRoutine(obj, spawnPos, groundTargetPos, thrower));
        }
        else
        {
            Transform parachuteTr = obj.transform.Find("Parachute");
            if (parachuteTr != null) parachuteTr.gameObject.SetActive(false);

            if (thrower != null)
            {
                thrower.enabled = true;
                thrower.ResetTimer();
            }
        }
    }

    private IEnumerator ParachuteDropRoutine(GameObject characterObj, Vector3 skyStartPos, Vector3 groundTargetPos, ThrowLaundry thrower)
    {
        if (characterObj == null) yield break;

        // 1. Scriptleri ve fiziği dondur
        if (thrower != null) thrower.enabled = false;

        MonoBehaviour[] allScripts = characterObj.GetComponentsInChildren<MonoBehaviour>();
        List<MonoBehaviour> disabledScripts = new List<MonoBehaviour>();
        foreach (var s in allScripts)
        {
            if (s != null && s.enabled && s != thrower)
            {
                s.enabled = false;
                disabledScripts.Add(s);
            }
        }

        Rigidbody2D rb = characterObj.GetComponent<Rigidbody2D>();
        bool wasSimulated = false;
        if (rb != null)
        {
            wasSimulated = rb.simulated;
            rb.simulated = false;
            rb.linearVelocity = Vector2.zero;
        }

        Transform parachuteTr = characterObj.transform.Find("Parachute");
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

        // 3. Yere temas: Tok iniş sesini çal
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayCharacterLandSound();
        }

        // Paraşütü ayırıp zemine bırak
        if (parachuteTr != null)
        {
            parachuteTr.position = groundTargetPos + new Vector3(0.35f, 0.1f, 0f);
            parachuteTr.rotation = Quaternion.Euler(0f, 0f, Random.Range(-15f, 15f));

            if (parachuteTr.TryGetComponent<Parachute>(out var parachuteScript))
            {
                parachuteScript.DetachAndDestroy();
            }
            else
            {
                parachuteTr.SetParent(null);
                Destroy(parachuteTr.gameObject, 1.5f);
            }
        }

        // Yere inince ezilme yaylanması (Squash & Stretch)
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

        foreach (var data in characterTypes)
        {
            if (data == null) continue;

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