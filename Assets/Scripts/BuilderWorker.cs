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

    [Header("Vuruş Noktası & Kod Tabanlı VFX Ayarları")]
    [Tooltip("Kıvılcım ve tozların çıkacağı uç nokta (Boş bırakılırsa otomatik hesaplanır)")]
    [SerializeField] private Transform impactPoint;
    [Tooltip("Otomatik nokta hesaplanırken işçinin merkezine eklenecek ofset")]
    [SerializeField] private Vector3 impactOffset = new Vector3(0.35f, -0.15f, 0f);
    [SerializeField] private string vfxSortingLayer = "Fx";
    [SerializeField] private int vfxSortingOrder = 600;
    [Tooltip("Tüm kıvılcım ve tozların genel boyut çarpanı")]
    [SerializeField] private float vfxScaleMultiplier = 1.8f;

    [Header("Efekt & Ses (Opsiyonel Harici Referans)")]
    [SerializeField] private ParticleSystem impactSparksPS;
    [SerializeField] private AudioSource hammerHitAudio;

    [Header("Editör Test Ayarı")]
    [SerializeField] private int testLoopCount = 2;

    private Coroutine _workRoutine;
    private ParticleSystem _proceduralSparksPS;
    private ParticleSystem _proceduralDustPS;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);

        SetupProceduralImpactVFX();
    }

    private void OnDestroy()
    {
        if (_proceduralSparksPS != null) Destroy(_proceduralSparksPS.gameObject);
        if (_proceduralDustPS != null) Destroy(_proceduralDustPS.gameObject);
    }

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
                        TriggerImpactEffects();
                    }

                    yield return new WaitForSeconds(frameInterval);
                }
            }
        }
        else
        {
            TriggerImpactEffects();
            yield return new WaitForSeconds(0.6f);
        }

        _workRoutine = null;
        onComplete?.Invoke();
    }

    private void TriggerImpactEffects()
    {
        Vector3 hitWorldPos = GetImpactWorldPosition();

        if (impactSparksPS != null)
        {
            impactSparksPS.Play();
        }

        if (_proceduralSparksPS != null)
        {
            _proceduralSparksPS.transform.position = hitWorldPos;
            _proceduralSparksPS.Play();
        }

        if (_proceduralDustPS != null)
        {
            _proceduralDustPS.transform.position = hitWorldPos;
            _proceduralDustPS.Play();
        }

        if (hammerHitAudio != null)
        {
            hammerHitAudio.pitch = UnityEngine.Random.Range(0.92f, 1.1f);
            hammerHitAudio.Play();
        }
        else if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayHammerHitSound();
        }
    }

    private Vector3 GetImpactWorldPosition()
    {
        if (impactPoint != null) return impactPoint.position;

        float dirX = (spriteRenderer != null && spriteRenderer.flipX) ? -1f : 1f;
        Vector3 adjustedOffset = new Vector3(impactOffset.x * dirX, impactOffset.y, impactOffset.z);
        return transform.position + adjustedOffset;
    }

    private void SetupProceduralImpactVFX()
    {
        Material sharedMat = SharedParticleMaterial.Get();
        float scale = Mathf.Max(0.2f, vfxScaleMultiplier);

        // --- 1. KIVILCIM PARTİKÜLLERİ (Daha büyük, bol ve uzağa sıçrayan kıvılcımlar) ---
        GameObject sparkObj = new GameObject("VFX_ProceduralHammerSparks");
        _proceduralSparksPS = sparkObj.AddComponent<ParticleSystem>();
        _proceduralSparksPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystemRenderer sparkRend = sparkObj.GetComponent<ParticleSystemRenderer>();
        sparkRend.sharedMaterial = sharedMat;
        sparkRend.sortingLayerName = vfxSortingLayer;
        sparkRend.sortingOrder = vfxSortingOrder + 1;

        var sMain = _proceduralSparksPS.main;
        sMain.playOnAwake = false;
        sMain.loop = false;
        sMain.duration = 0.25f;
        sMain.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.50f);
        sMain.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 8.5f);
        sMain.startSize = new ParticleSystem.MinMaxCurve(0.22f * scale, 0.38f * scale);
        sMain.gravityModifier = 1.8f;
        sMain.simulationSpace = ParticleSystemSimulationSpace.World;
        sMain.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.95f, 0.4f, 1f),
            new Color(1f, 0.42f, 0.08f, 1f)
        );

        var sEmission = _proceduralSparksPS.emission;
        sEmission.enabled = true;
        sEmission.rateOverTime = 0f;
        sEmission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 24, 34) });

        var sShape = _proceduralSparksPS.shape;
        sShape.enabled = true;
        sShape.shapeType = ParticleSystemShapeType.Circle;
        sShape.radius = 0.14f;

        var sSizeLife = _proceduralSparksPS.sizeOverLifetime;
        sSizeLife.enabled = true;
        AnimationCurve sparkCurve = new AnimationCurve();
        sparkCurve.AddKey(0f, 1f);
        sparkCurve.AddKey(1f, 0.15f);
        sSizeLife.size = new ParticleSystem.MinMaxCurve(1f, sparkCurve);

        // --- 2. TOZ BULUTU PARTİKÜLLERİ (Daha hacimli ve belirgin toz bulutu) ---
        GameObject dustObj = new GameObject("VFX_ProceduralHammerDust");
        _proceduralDustPS = dustObj.AddComponent<ParticleSystem>();
        _proceduralDustPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystemRenderer dustRend = dustObj.GetComponent<ParticleSystemRenderer>();
        dustRend.sharedMaterial = sharedMat;
        dustRend.sortingLayerName = vfxSortingLayer;
        dustRend.sortingOrder = vfxSortingOrder;

        var dMain = _proceduralDustPS.main;
        dMain.playOnAwake = false;
        dMain.loop = false;
        dMain.duration = 0.3f;
        dMain.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.80f);
        dMain.startSpeed = new ParticleSystem.MinMaxCurve(2.0f, 4.2f);
        dMain.startSize = new ParticleSystem.MinMaxCurve(0.55f * scale, 0.95f * scale);
        dMain.gravityModifier = -0.18f;
        dMain.simulationSpace = ParticleSystemSimulationSpace.World;
        dMain.startColor = new Color(0.92f, 0.89f, 0.84f, 0.82f);

        var dEmission = _proceduralDustPS.emission;
        dEmission.enabled = true;
        dEmission.rateOverTime = 0f;
        dEmission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 16, 24) });

        var dShape = _proceduralDustPS.shape;
        dShape.enabled = true;
        dShape.shapeType = ParticleSystemShapeType.Circle;
        dShape.radius = 0.22f;

        var dLimitVel = _proceduralDustPS.limitVelocityOverLifetime;
        dLimitVel.enabled = true;
        dLimitVel.dampen = 0.35f;

        var dSizeLife = _proceduralDustPS.sizeOverLifetime;
        dSizeLife.enabled = true;
        AnimationCurve dustSizeCurve = new AnimationCurve();
        dustSizeCurve.AddKey(0f, 0.65f);
        dustSizeCurve.AddKey(1f, 1.85f);
        dSizeLife.size = new ParticleSystem.MinMaxCurve(1f, dustSizeCurve);

        var dColorLife = _proceduralDustPS.colorOverLifetime;
        dColorLife.enabled = true;
        Gradient dustGrad = new Gradient();
        dustGrad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.85f, 0.82f, 0.78f), 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0.82f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        dColorLife.color = dustGrad;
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