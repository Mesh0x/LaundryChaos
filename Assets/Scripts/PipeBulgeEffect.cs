using System.Collections;
using UnityEngine;

public class PipeBulgeEffect : MonoBehaviour
{
    [Header("Boru Segmentleri (Sırayla)")]
    [Tooltip("Eğer borun tek parçaysa sadece o objeyi koy. Parçalıysa sırasıyla segmentleri at.")]
    [SerializeField] private Transform[] pipeSegments;

    [Header("Şişme (Bulge) Ayarları")]
    [SerializeField] private float bulgeScaleMultiplier = 1.35f; // Ne kadar şişecek?
    [SerializeField] private float travelDuration = 0.45f;      // Baştan sona geçiş süresi

    public void TriggerPipeBulge()
    {
        StopAllCoroutines();
        StartCoroutine(BulgeRoutine());
    }

    private IEnumerator BulgeRoutine()
    {
        if (pipeSegments == null || pipeSegments.Length == 0) yield break;

        float timePerSegment = travelDuration / pipeSegments.Length;

        for (int i = 0; i < pipeSegments.Length; i++)
        {
            Transform segment = pipeSegments[i];
            if (segment != null)
            {
                StartCoroutine(SingleSegmentBulge(segment, timePerSegment * 1.5f));
            }
            yield return new WaitForSeconds(timePerSegment);
        }
    }

    private IEnumerator SingleSegmentBulge(Transform target, float duration)
    {
        Vector3 initialScale = target.localScale;
        // Borunun kalınlık eksenine göre şişir (Örn: Boru yataysa Y ekseni şişer)
        Vector3 bulgedScale = new Vector3(initialScale.x * 1.1f, initialScale.y * bulgeScaleMultiplier, initialScale.z);

        float half = duration * 0.5f;
        float elapsed = 0f;

        // Şişme
        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            target.localScale = Vector3.Lerp(initialScale, bulgedScale, elapsed / half);
            yield return null;
        }

        // İnme
        elapsed = 0f;
        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            target.localScale = Vector3.Lerp(bulgedScale, initialScale, elapsed / half);
            yield return null;
        }

        target.localScale = initialScale;
    }
}