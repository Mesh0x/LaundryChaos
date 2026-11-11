using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DirtyLaundryFabricator : MonoBehaviour
{
    [Header("Karakter / Makine Verisi")]
    [Tooltip("Fabricator'ın kullanacağı CharacterTypeData")]
    [SerializeField] private CharacterTypeData characterData;

    [Header("Görsel & Obje")]
    [SerializeField] private Transform visualTransform;
    [SerializeField] private Transform throwPoint;

    [Header("Taban Ayarlar (Data Boşsa Kullanılır)")]
    [SerializeField] private float fallbackInterval = 3.5f;
    [SerializeField] private float fallbackDirtiness = 8.0f;
    [SerializeField] private float recoilDistance = 0.22f;

    [Header("Atış Alanı (Hedef Zemin)")]
    [SerializeField] private Vector2 targetGroundMin = new Vector2(-4f, -4f);
    [SerializeField] private Vector2 targetGroundMax = new Vector2(4f, -1f);

    [Header("Optimizasyon")]
    [Tooltip("Açıksa çamaşırlar LaundryPool'dan alınır. Sorun çıkarsa kapat (eski Instantiate davranışı).")]
    [SerializeField] private bool usePool = true;

    private const float SKILL_REFRESH_INTERVAL = 0.25f;

    private float _timer = 0f;
    private bool _isOperating = false;
    private Vector3 _origScale;
    private Vector3 _origThrowPos;

    // Skill değerleri cache
    private float _speedBonus = 0f;
    private float _extraDirt = 0f;
    private float _skillTimer = 0f;

    private ParticleSystem _burstSmokePS;
    private ParticleSystem _idleSteamPS;

    private float BaseInterval => characterData != null ? characterData.baseThrowInterval : fallbackInterval;

    private void Awake()
    {
        if (visualTransform != null) _origScale = visualTransform.localScale;
        else _origScale = transform.localScale;

        if (throwPoint == null) throwPoint = transform;
        _origThrowPos = throwPoint.localPosition;

        SetupProceduralVFX();
    }

    private void OnDisable()
    {
        // Juice coroutine ortada kesilirse scale/pozisyon bozuk kalmasın
        Transform targetTr = visualTransform != null ? visualTransform : transform;
        targetTr.localScale = _origScale;
        if (throwPoint != null) throwPoint.localPosition = _origThrowPos;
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

    private void RefreshSkillCache(bool force)
    {
        if (!force)
        {
            _skillTimer -= Time.deltaTime;
            if (_skillTimer > 0f) return;
        }
        _skillTimer = SKILL_REFRESH_INTERVAL;

        _speedBonus = 0f;
        if (characterData != null && characterData.affectedBySkillTree)
        {
            if (SkillTreeManager.Instance != null)
            {
                _speedBonus = SkillTreeManager.Instance.GetTotalEffectValue(characterData.speedEffectType);
            }
            else if (SkillTreeGraphBuilder1.Instance != null)
            {
                _speedBonus = SkillTreeGraphBuilder1.Instance.GetTotalCalculatedEffectValue(characterData.speedEffectType);
            }
        }

        _extraDirt = 0f;
        if (SkillTreeManager.Instance != null)
        {
            _extraDirt = SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.FabricatorDirtiness);
        }
        else if (SkillTreeGraphBuilder1.Instance != null)
        {
            _extraDirt = SkillTreeGraphBuilder1.Instance.GetTotalCalculatedEffectValue(SkillData.SkillEffectType.FabricatorDirtiness);
        }
    }

    private void Update()
    {
        if (!_isOperating) return;

        ApplyIdleRumble();

        if (GameManager.Instance != null && GameManager.Instance.IsGroundFull)
        {
            return;
        }

        RefreshSkillCache(false);

        float speedMultiplier = 1f + _speedBonus;
        float finalInterval = Mathf.Max(0.2f, BaseInterval / speedMultiplier);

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
        float rumble = Mathf.Sin(Time.time * 14f) * 0.012f;
        targetTr.localScale = new Vector3(_origScale.x + rumble, _origScale.y - rumble, _origScale.z);
    }

    private void ProduceAndEjectLaundry()
    {
        if (characterData == null) return;

        // Kilitli olsun olmasın CharacterTypeData havuzundan ağırlığa göre seç
        LaundryData selectedData = characterData.GetRandomLaundryIgnoreLock();
        if (selectedData == null || selectedData.prefab == null) return;

        Vector3 randomTarget = new Vector3(
            Random.Range(targetGroundMin.x, targetGroundMax.x),
            Random.Range(targetGroundMin.y, targetGroundMax.y),
            0f
        );

        // Fırlatma anında güncel değer kullanılsın
        RefreshSkillCache(true);
        float totalDirt = fallbackDirtiness + _extraDirt;

        // Çamaşırı fırlat
        GameObject laundryObj;
        if (usePool && LaundryPool.Instance != null)
        {
            laundryObj = LaundryPool.Instance.Spawn(selectedData.prefab, throwPoint.position);
        }
        else
        {
            laundryObj = Instantiate(selectedData.prefab, throwPoint.position, Quaternion.identity);
        }

        if (laundryObj != null && laundryObj.TryGetComponent<LaundryBomb>(out var bomb))
        {
            bomb.InitializeThrow(throwPoint.position, randomTarget, null, selectedData);
            bomb.ApplyExternalDirtiness(totalDirt);
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.IncreaseGroundLaundry();
        }

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayFabricatorLaunchSound();
        }

        if (_burstSmokePS != null)
        {
            _burstSmokePS.Play();
        }

        StartCoroutine(LaunchJuiceRoutine());
    }

    private IEnumerator LaunchJuiceRoutine()
    {
        Transform targetTr = visualTransform != null ? visualTransform : transform;
        float duration = 0.18f;
        float elapsed = 0f;

        Vector3 squashScale = new Vector3(_origScale.x * 1.25f, _origScale.y * 0.75f, _origScale.z);
        Vector3 recoilPos = _origThrowPos - new Vector3(0f, recoilDistance, 0f);

        while (elapsed < duration * 0.35f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (duration * 0.35f);
            targetTr.localScale = Vector3.Lerp(_origScale, squashScale, t);
            if (throwPoint != null) throwPoint.localPosition = Vector3.Lerp(_origThrowPos, recoilPos, t);
            yield return null;
        }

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

    private void SetupProceduralVFX()
    {
        Material smoothParticleMat = SharedParticleMaterial.Get();

        GameObject burstObj = new GameObject("VFX_BurstSmoke");
        burstObj.transform.SetParent(throwPoint != null ? throwPoint : transform, false);
        burstObj.transform.localPosition = Vector3.zero;
        burstObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

        _burstSmokePS = burstObj.AddComponent<ParticleSystem>();
        _burstSmokePS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystemRenderer burstRend = burstObj.GetComponent<ParticleSystemRenderer>();
        burstRend.sharedMaterial = smoothParticleMat;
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

        GameObject idleObj = new GameObject("VFX_IdleSteam");
        idleObj.transform.SetParent(throwPoint != null ? throwPoint : transform, false);
        idleObj.transform.localPosition = Vector3.zero;
        idleObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

        _idleSteamPS = idleObj.AddComponent<ParticleSystem>();
        _idleSteamPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystemRenderer idleRend = idleObj.GetComponent<ParticleSystemRenderer>();
        idleRend.sharedMaterial = smoothParticleMat;
        idleRend.sortingOrder = 49;

        var iMain = _idleSteamPS.main;
        iMain.playOnAwake = false;
        iMain.loop = true;
        iMain.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
        iMain.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        iMain.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
        iMain.startColor = new Color(0.9f, 0.9f, 0.95f, 0.28f);
        iMain.simulationSpace = ParticleSystemSimulationSpace.World;

        var iEmission = _idleSteamPS.emission;
        iEmission.enabled = true;
        iEmission.rateOverTime = 4f;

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
}