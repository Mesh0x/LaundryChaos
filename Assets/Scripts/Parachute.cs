using System.Collections;
using UnityEngine;

public class Parachute : MonoBehaviour
{
    [Header("Yok Olma Ayarları")]
    [SerializeField] private float stayDuration = 1.0f;
    [SerializeField] private float fadeDuration = 0.6f;

    private SpriteRenderer _sr;

    private void Awake()
    {
        _sr = GetComponentInChildren<SpriteRenderer>();
    }

    public void DetachAndDestroy()
    {
        transform.SetParent(null);
        Destroy(gameObject, stayDuration + fadeDuration + 0.1f);
        StartCoroutine(FadeRoutine());
    }

    private IEnumerator FadeRoutine()
    {
        yield return new WaitForSeconds(stayDuration);

        if (_sr != null)
        {
            Color startColor = _sr.color;
            float elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / fadeDuration);

                Color c = startColor;
                c.a = Mathf.Lerp(startColor.a, 0f, t);
                _sr.color = c;

                yield return null;
            }
        }

        Destroy(gameObject);
    }
}