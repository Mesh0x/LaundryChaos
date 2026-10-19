using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Parachute : MonoBehaviour
{
    [Header("Yok Olma Ayarları")]
    [SerializeField] private float stayDuration = 1.0f;
    [SerializeField] private float fadeDuration = 0.6f;

    private readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>();
    private bool _detached = false;

    private void Awake()
    {
        CacheRenderers();
    }

    private void CacheRenderers()
    {
        _renderers.Clear();
        SpriteRenderer[] found = GetComponentsInChildren<SpriteRenderer>(true);
        if (found != null)
        {
            _renderers.AddRange(found);
        }
    }

    /// <summary>
    /// Karakter yere İNDİKTEN SONRA bir kez çağır.
    /// </summary>
    public void DetachAndDestroy()
    {
        // Çift çağrıyı engelle
        if (_detached) return;
        _detached = true;

        // 1. Karakterden kopar
        transform.SetParent(null, true);

        // 2. Kapalıysa tekrar aç
        enabled = true;
        gameObject.SetActive(true);

        // 3. Renderer listesini garantiye al
        if (_renderers.Count == 0)
        {
            CacheRenderers();
        }

        // 4. Garanti sigorta (timeScale'den bağımsız çalışması için coroutine içinde de var)
        Destroy(gameObject, stayDuration + fadeDuration + 0.5f);

        // 5. Fade başlat
        StopAllCoroutines();
        StartCoroutine(FadeRoutine());
    }

    private IEnumerator FadeRoutine()
    {
        // timeScale 0 olsa bile çalışsın
        yield return new WaitForSecondsRealtime(stayDuration);

        List<Color> startColors = new List<Color>(_renderers.Count);
        for (int i = 0; i < _renderers.Count; i++)
        {
            startColors.Add(_renderers[i] != null ? _renderers[i].color : Color.white);
        }

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);

            for (int i = 0; i < _renderers.Count; i++)
            {
                if (_renderers[i] == null) continue;

                Color c = startColors[i];
                c.a = Mathf.Lerp(startColors[i].a, 0f, t);
                _renderers[i].color = c;
            }

            yield return null;
        }

        Destroy(gameObject);
    }
}