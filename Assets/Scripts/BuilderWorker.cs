using System;
using System.Collections;
using UnityEngine;

public class BuilderWorker : MonoBehaviour
{
    [Header("Görsel & Çekiç Vurma Kareleri (6-8 Frame)")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [Tooltip("Aseprite'dan çıkardığın 6-8 karelik çekiç vurma spritelarını sırayla buraya sürükle")]
    [SerializeField] private Sprite[] hammerFrames;
    [SerializeField] private float fps = 14f;
    [Tooltip("Kaçıncı karede (0'dan başlar) çekiç vuruş sesi ve kıvılcım tetiklensin?")]
    [SerializeField] private int impactFrameIndex = 3;

    [Header("Efekt & Ses (Opsiyonel)")]
    [SerializeField] private ParticleSystem impactSparksPS;
    [SerializeField] private AudioSource hammerHitAudio;

    [Header("Editör Test Ayarı")]
    [SerializeField] private int testLoopCount = 2;

    private Coroutine _workRoutine;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
    }

    /// <summary>
    /// Belirlenen tur sayısı kadar çekiç vurma animasyonunu oynatır ve bitince onComplete tetikler.
    /// </summary>
    public void StartWorking(int loopCount, Action onComplete = null)
    {
        gameObject.SetActive(true);

        if (_workRoutine != null)
            StopCoroutine(_workRoutine);

        _workRoutine = StartCoroutine(WorkRoutine(Mathf.Max(1, loopCount), onComplete));
    }

    public void StopWorking()
    {
        if (_workRoutine != null)
        {
            StopCoroutine(_workRoutine);
            _workRoutine = null;
        }
    }

    private IEnumerator WorkRoutine(int loops, Action onComplete)
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);

        if (spriteRenderer != null && hammerFrames != null && hammerFrames.Length > 0)
        {
            float frameInterval = 1f / Mathf.Max(1f, fps);
            int clampedImpact = Mathf.Clamp(impactFrameIndex, 0, hammerFrames.Length - 1);

            for (int loop = 0; loop < loops; loop++)
            {
                for (int f = 0; f < hammerFrames.Length; f++)
                {
                    if (hammerFrames[f] != null)
                        spriteRenderer.sprite = hammerFrames[f];

                    if (f == clampedImpact)
                    {
                        if (impactSparksPS != null) impactSparksPS.Play();
                        if (hammerHitAudio != null) hammerHitAudio.Play();
                    }

                    yield return new WaitForSeconds(frameInterval);
                }
            }
        }
        else
        {
            yield return new WaitForSeconds(0.6f);
        }

        _workRoutine = null;
        onComplete?.Invoke();
    }

    [ContextMenu("Test: Çekiç Animasyonunu Oynat")]
    public void TestHammerAnimation()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[BuilderWorker] Testi çalıştırmak için önce Play moduna geçmelisin.");
            return;
        }

        StartWorking(testLoopCount, () =>
        {
            Debug.Log("<color=green>[BuilderWorker]</color> Test animasyonu tamamlandı!");
        });
    }
}