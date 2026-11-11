using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

public class ParachuteDropHelper : MonoBehaviour
{
    public static ParachuteDropHelper Instance { get; private set; }

    [Header("Paraşüt Prefab'ı (Opsiyonel Görsel)")]
    [Tooltip("Eğer boş bırakılırsa objenin çocuklarında 'Parachute' isimli bir obje aranır.")]
    [SerializeField] private GameObject defaultParachutePrefab;

    [Header("İniş Dinamiği")]
    [SerializeField] private float defaultSkySpawnY = 5.5f;
    [SerializeField] private float defaultDuration = 1.6f;
    [SerializeField] private float defaultSwayAmount = 0.35f;
    [SerializeField] private float defaultSwayFrequency = 7f;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Herhangi bir objeyi gökten hedef pozisyona paraşütle indirir.
    /// Kullanım: ParachuteDropHelper.DropFromSky(yeniMakine, hedefNokta, () => Debug.Log("İndi!"));
    /// </summary>
    public static void DropFromSky(GameObject targetObj, Vector3 groundTargetPos, Action onLand = null, float skyY = 0f, float duration = 0f)
    {
        if (targetObj == null) return;

        ParachuteDropHelper helper = Instance;
        if (helper == null)
        {
            GameObject helperObj = new GameObject("ParachuteDropHelper");
            helper = helperObj.AddComponent<ParachuteDropHelper>();
        }

        helper.StartCoroutine(helper.DropRoutine(targetObj, groundTargetPos, onLand, skyY, duration));
    }

    private IEnumerator DropRoutine(GameObject targetObj, Vector3 groundTargetPos, Action onLand, float customSkyY, float customDuration)
    {
        float skyY = customSkyY > 0f ? customSkyY : (groundTargetPos.y + defaultSkySpawnY);
        float duration = customDuration > 0f ? customDuration : defaultDuration;
        Vector3 skyStartPos = new Vector3(groundTargetPos.x, skyY, groundTargetPos.z);

        Transform parachuteTr = FindOrAttachParachute(targetObj);

        // İniş esnasında varsa Rigidbody ve mekanik scriptleri geçici durdur
        Rigidbody2D rb = targetObj.GetComponent<Rigidbody2D>();
        bool wasSimulated = false;
        if (rb != null)
        {
            wasSimulated = rb.simulated;
            rb.simulated = false;
            rb.linearVelocity = Vector2.zero;
        }

        Collider2D col = targetObj.GetComponent<Collider2D>();
        bool wasColEnabled = col != null && col.enabled;
        if (col != null) col.enabled = false;

        targetObj.transform.position = skyStartPos;
        targetObj.SetActive(true);
        if (parachuteTr != null) parachuteTr.gameObject.SetActive(true);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (targetObj == null) yield break;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float currentY = Mathf.Lerp(skyStartPos.y, groundTargetPos.y, t);
            float swayOffset = Mathf.Sin(t * Mathf.PI * defaultSwayFrequency) * defaultSwayAmount * (1f - t);
            float currentX = Mathf.Lerp(skyStartPos.x, groundTargetPos.x, t) + swayOffset;

            targetObj.transform.position = new Vector3(currentX, currentY, groundTargetPos.z);
            targetObj.transform.rotation = Quaternion.Euler(0f, 0f, -swayOffset * 22f);

            yield return null;
        }

        targetObj.transform.position = groundTargetPos;
        targetObj.transform.rotation = Quaternion.identity;

        // Paraşütü ayır ve yerde soldur
        if (parachuteTr != null)
        {
            DetachAndFadeParachute(parachuteTr, groundTargetPos + new Vector3(0.35f, 0.15f, 0f));
        }

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayCharacterLandSound();
        }

        // Yere inme esnemesi (Squash & Stretch)
        Vector3 origScale = targetObj.transform.localScale;
        targetObj.transform.localScale = new Vector3(origScale.x * 1.22f, origScale.y * 0.78f, origScale.z);

        float squashTime = 0.10f;
        float squashElapsed = 0f;
        while (squashElapsed < squashTime)
        {
            if (targetObj == null) yield break;
            squashElapsed += Time.deltaTime;
            targetObj.transform.localScale = Vector3.Lerp(
                new Vector3(origScale.x * 1.22f, origScale.y * 0.78f, origScale.z),
                origScale,
                squashElapsed / squashTime
            );
            yield return null;
        }
        targetObj.transform.localScale = origScale;

        // Eski fizik ve çarpışmaları geri aç
        if (rb != null) rb.simulated = wasSimulated;
        if (col != null) col.enabled = wasColEnabled;

        onLand?.Invoke();
    }

    private Transform FindOrAttachParachute(GameObject targetObj)
    {
        Transform[] all = targetObj.GetComponentsInChildren<Transform>(true);
        foreach (Transform t in all)
        {
            if (t == targetObj.transform) continue;
            string n = t.name.ToLowerInvariant();
            if (n.Contains("parachute") || n.Contains("parasut")) return t;
        }

        if (defaultParachutePrefab != null)
        {
            GameObject spawnedP = Instantiate(defaultParachutePrefab, targetObj.transform.position, Quaternion.identity, targetObj.transform);
            return spawnedP.transform;
        }

        return null;
    }

    private void DetachAndFadeParachute(Transform parachuteTr, Vector3 worldPos)
    {
        parachuteTr.SetParent(null, true);
        parachuteTr.position = worldPos;
        parachuteTr.rotation = Quaternion.Euler(0f, 0f, Random.Range(-12f, 12f));

        SpriteRenderer[] renderers = parachuteTr.GetComponentsInChildren<SpriteRenderer>(true);
        Destroy(parachuteTr.gameObject, 1.8f);
        StartCoroutine(FadeParachuteRoutine(parachuteTr.gameObject, renderers));
    }

    private IEnumerator FadeParachuteRoutine(GameObject obj, SpriteRenderer[] renderers)
    {
        yield return new WaitForSeconds(0.8f);
        if (obj == null) yield break;

        float fadeDuration = 0.5f;
        float elapsed = 0f;
        Color[] startColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            startColors[i] = renderers[i] != null ? renderers[i].color : Color.white;
        }

        while (elapsed < fadeDuration)
        {
            if (obj == null) yield break;
            elapsed += Time.deltaTime;
            float t = elapsed / fadeDuration;

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Color c = startColors[i];
                c.a = Mathf.Lerp(startColors[i].a, 0f, t);
                renderers[i].color = c;
            }
            yield return null;
        }

        if (obj != null) Destroy(obj);
    }
}