using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DirtyLaundryFabricator : MonoBehaviour
{
    [Header("Görsel & Obje")]
    [SerializeField] private Transform visualTransform; // Squash-stretch ve idle titreme için
    [SerializeField] private Transform throwPoint;      // Çamaşırın fırlayacağı baca noktası

    [Header("Taban Ayarlar")]
    [SerializeField] private float baseInterval = 3.5f;
    [SerializeField] private float baseDirtiness = 8.0f;

    [Header("Atış Alanı (Bu Makineye Özel Hedef Zemin)")]
    [SerializeField] private Vector2 targetGroundMin = new Vector2(-4f, -4f);
    [SerializeField] private Vector2 targetGroundMax = new Vector2(4f, -1f);

    [Header("Geri Tepme (Recoil) Ayarları")]
    [SerializeField] private float recoilDistance = 0.22f;

    private float _timer = 0f;
    private bool _isOperating = false;
    private Vector3 _origScale;
    private Vector3 _origThrowPos;
    private ThrowLaundry _throwLaundryCache;

    // Partikül Sistemleri
    private ParticleSystem _burstSmokePS; // Fırlatma anındaki patlama dumanı
    private ParticleSystem _idleSteamPS;  // Sürekli tütünen narin buhar

    private void Awake()
    {
        if (visualTransform != null) _origScale = visualTransform.localScale;
        else _origScale = transform.localScale;

        if (throwPoint == null) throwPoint = transform;
        _origThrowPos = throwPoint.localPosition;

        SetupProceduralVFX();
    }

    private void Start()
    {
        _throwLaundryCache = FindFirstObjectByType<ThrowLaundry>();
    }

    public void SetOperating(bool state)
    {
        _isOperating = state;
        gameObject.SetActive(state);

        if (_idleSteamPS != null)
        {
            if (state) _idleSteamPS.Play();
            else _idleSteamPS.Stop();
        }
    }

    private void Update()
    {
        if (!_isOperating) return;

        // 1. Boşta çalışma (Idle) hissi: Motorun hafif titreşimi
        ApplyIdleRumble();

        // Zemin doluysa veya başka engel varsa üretimi beklet
        if (GameManager.Instance != null && GameManager.Instance.IsGroundFull)
        {
            return;
        }

        // Hız çarpanı
        float speedMultiplier = 1f;
        if (SkillTreeManager.Instance != null)
        {
            speedMultiplier += SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.FabricatorInterval);
        }
        else if (SkillTreeGraphBuilder1.Instance != null)
        {
            speedMultiplier += SkillTreeGraphBuilder1.Instance.GetTotalCalculatedEffectValue(SkillData.SkillEffectType.FabricatorInterval);
        }

        float finalInterval = Mathf.Max(0.25f, baseInterval / speedMultiplier);

        _timer += Time.deltaTime;
        if (_timer >= finalInterval)
        {
            _timer = 0f;
            ProduceAndEjectLaundry();
        }
    }

    private void ApplyIdleRumble()
    {
        Transform targetTr = visualTransform != null ? visualTransform : transform;
        // Motorun çalıştığını hissettiren minik sinüs nefesi
        float rumble = Mathf.Sin(Time.time * 14f) * 0.012f;
        targetTr.localScale = new Vector3(_origScale.x + rumble, _origScale.y - rumble, _origScale.z);
    }

    private LaundryData GetRandomUnlockedLaundry()
    {
        if (_throwLaundryCache == null)
        {
            _throwLaundryCache = FindFirstObjectByType<ThrowLaundry>();
        }

        if (_throwLaundryCache == null || _throwLaundryCache.typeData == null || _throwLaundryCache.typeData.laundryPool == null)
        {
            return null;
        }

        List<LaundryData> unlockedList = new List<LaundryData>();
        var pool = _throwLaundryCache.typeData.laundryPool;

        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] != null && pool[i].isUnlocked && pool[i].prefab != null)
            {
                unlockedList.Add(pool[i]);
            }
        }

        if (unlockedList.Count == 0) return null;

        return unlockedList[Random.Range(0, unlockedList.Count)];
    }

    private void ProduceAndEjectLaundry()
    {
        LaundryData selectedData = GetRandomUnlockedLaundry();
        if (selectedData == null || selectedData.prefab == null) return;

        Vector3 randomTarget = new Vector3(
            Random.Range(targetGroundMin.x, targetGroundMax.x),
            Random.Range(targetGroundMin.y, targetGroundMax.y),
            0f
        );

        float extraDirt = 0f;
        if (SkillTreeManager.Instance != null)
        {
            extraDirt = SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.FabricatorDirtiness);
        }
        else if (SkillTreeGraphBuilder1.Instance != null)
        {
            extraDirt = SkillTreeGraphBuilder1.Instance.GetTotalCalculatedEffectValue(SkillData.SkillEffectType.FabricatorDirtiness);
        }

        float totalDirt = baseDirtiness + extraDirt;

        // Çamaşırı fırlat
        GameObject laundryObj = Instantiate(selectedData.prefab, throwPoint.position, Quaternion.identity);
        if (laundryObj.TryGetComponent<LaundryBomb>(out var bomb))
        {
            bomb.InitializeThrow(throwPoint.position, randomTarget, null, selectedData);
            bomb.ApplyExternalDirtiness(totalDirt);
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.IncreaseGroundLaundry();
        }

        // 1. Prosedürel Pnömatik Fırlatma Sesi
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayFabricatorLaunchSound();
        }

        // 2. Patlama dumanı fışkırtma
        if (_burstSmokePS != null)
        {
            _burstSmokePS.Play();
        }

        // 3. Güçlü geri tepme ve squash-stretch
        StartCoroutine(LaunchJuiceRoutine());
    }

    private IEnumerator LaunchJuiceRoutine()
    {
        Transform targetTr = visualTransform != null ? visualTransform : transform;
        float duration = 0.18f;
        float elapsed = 0f;

        Vector3 squashScale = new Vector3(_origScale.x * 1.25f, _origScale.y * 0.75f, _origScale.z);
        Vector3 recoilPos = _origThrowPos - new Vector3(0f, recoilDistance, 0f);

        // Darbe ve geri tepme
        while (elapsed < duration * 0.35f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (duration * 0.35f);
            targetTr.localScale = Vector3.Lerp(_origScale, squashScale, t);
            if (throwPoint != null) throwPoint.localPosition = Vector3.Lerp(_origThrowPos, recoilPos, t);
            yield return null;
        }

        // Geri yaylanma
        elapsed = 0f;
        Vector3 stretchScale = new Vector3(_origScale.x * 0.90f, _origScale.y * 1.15f, _origScale.z);

        while (elapsed < duration * 0.65f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (duration * 0.65f);
            targetTr.localScale = Vector3.Lerp(stretchScale, _origScale, t);
            if (throwPoint != null) throwPoint.localPosition = Vector3.Lerp(recoilPos, _origThrowPos, t);
            yield return null;
        }

        targetTr.localScale = _origScale;
        if (throwPoint != null) throwPoint.localPosition = _origThrowPos;
    }

    // -------------------------------------------------------------
    // KODLA YUMUŞAK DOKULU (RADIAL) PARTİKÜL SİSTEMLERİ KURULUMU
    // -------------------------------------------------------------
    private void SetupProceduralVFX()
    {
        // Kare görünümü önleyen yuvarlak yumuşak buhar dokusu üret
        Material smoothParticleMat = CreateSmoothParticleMaterial();

        // 1. Atış Anı Patlama Dumanı (Burst)
        GameObject burstObj = new GameObject("VFX_BurstSmoke");
        burstObj.transform.SetParent(throwPoint != null ? throwPoint : transform, false);
        burstObj.transform.localPosition = Vector3.zero;
        burstObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

        _burstSmokePS = burstObj.AddComponent<ParticleSystem>();
        ParticleSystemRenderer burstRend = burstObj.GetComponent<ParticleSystemRenderer>();
        burstRend.material = smoothParticleMat;
        burstRend.sortingOrder = 50;

        var bMain = _burstSmokePS.main;
        bMain.playOnAwake = false;
        bMain.loop = false;
        bMain.duration = 0.3f;
        bMain.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.5f);
        bMain.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 5.5f);
        bMain.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        bMain.startColor = new Color(0.95f, 0.95f, 0.95f, 0.75f);
        bMain.simulationSpace = ParticleSystemSimulationSpace.World;

        var bEmission = _burstSmokePS.emission;
        bEmission.enabled = true;
        bEmission.rateOverTime = 0f;
        bEmission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 12, 18) });

        var bShape = _burstSmokePS.shape;
        bShape.enabled = true;
        bShape.shapeType = ParticleSystemShapeType.Cone;
        bShape.angle = 18f;
        bShape.radius = 0.1f;

        var bSizeLife = _burstSmokePS.sizeOverLifetime;
        bSizeLife.enabled = true;
        AnimationCurve bCurve = new AnimationCurve();
        bCurve.AddKey(0f, 0.5f);
        bCurve.AddKey(1f, 1.8f);
        bSizeLife.size = new ParticleSystem.MinMaxCurve(1f, bCurve);

        var bColorLife = _burstSmokePS.colorOverLifetime;
        bColorLife.enabled = true;
        Gradient bGrad = new Gradient();
        bGrad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.8f, 0.8f, 0.85f), 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        bColorLife.color = bGrad;

        // 2. Makine Açıkken Boşta Sürekli Tütünen Buhar (Idle Steam)
        GameObject idleObj = new GameObject("VFX_IdleSteam");
        idleObj.transform.SetParent(throwPoint != null ? throwPoint : transform, false);
        idleObj.transform.localPosition = Vector3.zero;
        idleObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

        _idleSteamPS = idleObj.AddComponent<ParticleSystem>();
        ParticleSystemRenderer idleRend = idleObj.GetComponent<ParticleSystemRenderer>();
        idleRend.material = smoothParticleMat;
        idleRend.sortingOrder = 49;

        var iMain = _idleSteamPS.main;
        iMain.playOnAwake = true;
        iMain.loop = true;
        iMain.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
        iMain.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.2f); // Ağır ağır yukarı süzülen buhar
        iMain.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
        iMain.startColor = new Color(0.9f, 0.9f, 0.95f, 0.28f); // Çok narin şeffaf
        iMain.simulationSpace = ParticleSystemSimulationSpace.World;

        var iEmission = _idleSteamPS.emission;
        iEmission.enabled = true;
        iEmission.rateOverTime = 4f; // Saniyede 4 narin duman kabarcığı

        var iShape = _idleSteamPS.shape;
        iShape.enabled = true;
        iShape.shapeType = ParticleSystemShapeType.Circle;
        iShape.radius = 0.08f;

        var iSizeLife = _idleSteamPS.sizeOverLifetime;
        iSizeLife.enabled = true;
        AnimationCurve iCurve = new AnimationCurve();
        iCurve.AddKey(0f, 0.4f);
        iCurve.AddKey(1f, 1.5f);
        iSizeLife.size = new ParticleSystem.MinMaxCurve(1f, iCurve);

        var iColorLife = _idleSteamPS.colorOverLifetime;
        iColorLife.enabled = true;
        Gradient iGrad = new Gradient();
        iGrad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0.25f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        iColorLife.color = iGrad;
    }

    private Material CreateSmoothParticleMaterial()
    {
        // 32x32 boyutunda dairesel gradyanlı yumuşak duman dokusu
        int res = 32;
        Texture2D tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Vector2 center = new Vector2((res - 1) * 0.5f, (res - 1) * 0.5f);
        float maxDist = (res - 1) * 0.5f;

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                float t = Mathf.Clamp01(dist / maxDist);
                // Merkezden dışa yumuşak (smoothstep) sönümleme
                float alpha = Mathf.SmoothStep(1f, 0f, t);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();

        Shader shader = Shader.Find("Sprites/Default");
        Material mat = new Material(shader);
        mat.mainTexture = tex;
        return mat;
    }
}