using System.Collections.Generic;
using UnityEngine;

public class Fan : MonoBehaviour
{
    [Header("Cihaz Durumu")]
    [SerializeField] private bool isUnlocked = false;
    [SerializeField] private bool isRunning = true;

    [Header("Kurutma Ayarları")]
    [SerializeField] private float baseDryingPower = 15f;
    [SerializeField] private LayerMask laundryLayer;

    [Header("Animasyon (Pervane)")]
    [SerializeField] private SpriteRenderer fanRenderer;
    [SerializeField] private Sprite[] animFrames;
    [SerializeField] private float baseFrameDelay = 0.08f;

    [Header("Rüzgar Görseli (VFX)")]
    [SerializeField] private Transform vfxSpawnPoint;
    [SerializeField] private float windLineInterval = 0.12f;
    [SerializeField] private float windLineWidth = 0.1f;
    [SerializeField] private Color windColor = new Color(0.9f, 0.97f, 1f, 1f);

    [Header("Ses (Motor)")]
    [SerializeField] private AudioSource fanAudioSource;

    private const int WIND_LINE_SEGMENTS = 20;
    private const float SKILL_REFRESH_INTERVAL = 0.25f;

    private float _animTimer = 0f;
    private int _frameIndex = 0;
    private readonly Collider2D[] _overlapResults = new Collider2D[50];
    private ContactFilter2D _contactFilter;

    // Skill değerleri her frame sorulmasın diye cache
    private float _skillBonus = 0f;
    private bool _canAutoBlow = false;
    private float _skillTimer = 0f;

    private Transform _windLineContainer;
    private float _windLineTimer = 0f;
    private readonly List<WindLine> _windLines = new List<WindLine>();
    private readonly Stack<WindLine> _windLinePool = new Stack<WindLine>();

    private static Material _sharedWindMaterial;

    // Tüm fan'lar için ortak geçici buffer'lar (GC üretmemek için)
    private static readonly Vector3[] _positionBuffer = new Vector3[WIND_LINE_SEGMENTS];
    private static readonly GradientColorKey[] _scratchColorKeys = new GradientColorKey[2];
    private static readonly GradientAlphaKey[] _scratchAlphaKeys = new GradientAlphaKey[4];
    private static Gradient _scratchGradient;

    private class WindLine
    {
        public LineRenderer lr;
        public float phase;
        public float speed;
        public float amplitude;
        public float length;
        public float lifetime;
        public float age;
        public Vector3 startPos;
        public Vector3 direction;
    }

    private void Awake()
    {
        if (fanRenderer == null) fanRenderer = GetComponent<SpriteRenderer>();
        if (vfxSpawnPoint == null) vfxSpawnPoint = transform;

        if (fanAudioSource == null)
        {
            fanAudioSource = gameObject.AddComponent<AudioSource>();
        }

        fanAudioSource.spatialBlend = 0.75f;
        fanAudioSource.rolloffMode = AudioRolloffMode.Linear;
        fanAudioSource.minDistance = 8f;
        fanAudioSource.maxDistance = 25f;
        fanAudioSource.loop = true;
        fanAudioSource.playOnAwake = false;

        _contactFilter = new ContactFilter2D();
        _contactFilter.SetLayerMask(laundryLayer);
        _contactFilter.useTriggers = Physics2D.queriesHitTriggers;

        if (_sharedWindMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            _sharedWindMaterial = new Material(shader);
        }

        if (_scratchGradient == null) _scratchGradient = new Gradient();

        SetupWindLines();
    }

    private void OnEnable()
    {
        _skillTimer = 0f; // açılışta skill değerlerini hemen yenile
    }

    public void SetUnlocked(bool state)
    {
        isUnlocked = state;
        gameObject.SetActive(state);

        if (!state && fanAudioSource != null) fanAudioSource.Stop();
        if (!state) ClearWindLines();
    }

    private void RefreshSkillCache()
    {
        _skillTimer -= Time.deltaTime;
        if (_skillTimer > 0f) return;
        _skillTimer = SKILL_REFRESH_INTERVAL;

        if (SkillTreeManager.Instance != null)
        {
            _skillBonus = SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.VentilatorPower);
            _canAutoBlow = SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.VentilatorAutoBlow) > 0;
        }
        else
        {
            _skillBonus = 0f;
            _canAutoBlow = false;
        }
    }

    private void Update()
    {
        if (!isUnlocked || !isRunning)
        {
            if (fanAudioSource != null && fanAudioSource.isPlaying) fanAudioSource.Stop();
            return;
        }

        RefreshSkillCache();

        float skillBonus = _skillBonus;
        float currentDryingPower = baseDryingPower * (1f + skillBonus);
        float currentFrameDelay = Mathf.Max(0.015f, baseFrameDelay / (1f + skillBonus));

        PlayAnimation(currentFrameDelay);
        DryLaundriesInSharedArea(currentDryingPower);
        UpdateAudio(skillBonus);
        UpdateWindLines(skillBonus);
    }

    private void PlayAnimation(float frameDelay)
    {
        if (animFrames == null || animFrames.Length == 0 || fanRenderer == null) return;

        _animTimer += Time.deltaTime;
        if (_animTimer >= frameDelay)
        {
            _animTimer = 0f;
            _frameIndex = (_frameIndex + 1) % animFrames.Length;
            fanRenderer.sprite = animFrames[_frameIndex];
        }
    }

    private void DryLaundriesInSharedArea(float power)
    {
        if (FanManager.Instance == null) return;

        Vector2 areaSize = FanManager.Instance.SharedDryingAreaSize;
        Transform centerT = FanManager.Instance.SharedAreaCenter;
        Vector3 centerPos = centerT != null ? centerT.position : transform.position;

        int count = Physics2D.OverlapBox(centerPos, areaSize, 0f, _contactFilter, _overlapResults);

        bool canAutoBlow = _canAutoBlow;
        float dryAmount = power * Time.deltaTime;

        for (int i = 0; i < count; i++)
        {
            if (_overlapResults[i].TryGetComponent<LaundryBomb>(out var laundry))
            {
                if (laundry.currentState == LaundryBomb.LaundryState.Wet)
                {
                    laundry.ApplyDrying(dryAmount);
                }

                if (canAutoBlow && laundry.currentState == LaundryBomb.LaundryState.Clean)
                {
                    if (DryerTargetZone.Instance != null)
                    {
                        laundry.FlyToDryerTarget(DryerTargetZone.Instance.TargetPoint.position);
                    }
                }
            }
        }
    }

    private void UpdateAudio(float skillBonus)
    {
        if (fanAudioSource == null) return;

        if (fanAudioSource.clip == null && SoundManager.Instance != null)
        {
            fanAudioSource.clip = SoundManager.Instance.GetFanMotorClip();
        }

        if (fanAudioSource.clip != null)
        {
            if (!fanAudioSource.isPlaying) fanAudioSource.Play();
            fanAudioSource.pitch = 1f + (skillBonus * 0.2f);
            fanAudioSource.volume = SoundManager.Instance != null ? SoundManager.Instance.SfxVolume : 0.8f;
        }
    }

    #region Rüzgar Görsel Efekti
    private void SetupWindLines()
    {
        Transform old = vfxSpawnPoint.Find("VFX_FanWind_Lines");
        if (old != null) Destroy(old.gameObject);

        GameObject container = new GameObject("VFX_FanWind_Lines");
        container.transform.SetParent(vfxSpawnPoint, false);
        _windLineContainer = container.transform;
        _windLines.Clear();
        _windLinePool.Clear();
    }

    private void ReleaseWindLine(WindLine wl)
    {
        if (wl.lr != null)
        {
            wl.lr.gameObject.SetActive(false);
            _windLinePool.Push(wl);
        }
    }

    private void ClearWindLines()
    {
        for (int i = 0; i < _windLines.Count; i++)
        {
            ReleaseWindLine(_windLines[i]);
        }
        _windLines.Clear();
    }

    private void UpdateWindLines(float skillBonus)
    {
        if (_windLineContainer == null) return;

        for (int i = _windLines.Count - 1; i >= 0; i--)
        {
            WindLine wl = _windLines[i];
            wl.age += Time.deltaTime;
            if (wl.age > wl.lifetime)
            {
                ReleaseWindLine(wl);
                _windLines.RemoveAt(i);
                continue;
            }
            wl.phase += Time.deltaTime * wl.speed * (1f + skillBonus * 0.3f);
            UpdateWindLineGeometry(wl);
        }

        _windLineTimer -= Time.deltaTime;
        float interval = windLineInterval / (1f + skillBonus * 0.5f);
        if (_windLineTimer <= 0f)
        {
            _windLineTimer = interval;
            SpawnWindLine();
        }
    }

    // Havuzdan çizgi al, yoksa yeni üret (LineRenderer ayarları sadece üretimde yapılır)
    private WindLine AcquireWindLine()
    {
        while (_windLinePool.Count > 0)
        {
            WindLine pooled = _windLinePool.Pop();
            if (pooled.lr == null) continue;

            pooled.lr.gameObject.SetActive(true);
            return pooled;
        }

        GameObject lineObj = new GameObject("WindLine");
        lineObj.transform.SetParent(_windLineContainer, false);

        LineRenderer lr = lineObj.AddComponent<LineRenderer>();
        lr.positionCount = WIND_LINE_SEGMENTS;
        lr.useWorldSpace = true;
        lr.numCapVertices = 2;
        lr.numCornerVertices = 2;
        lr.textureMode = LineTextureMode.Stretch;
        lr.alignment = LineAlignment.View;
        lr.sortingLayerName = "Fx";
        lr.sortingOrder = 100;

        AnimationCurve widthCurve = new AnimationCurve();
        widthCurve.AddKey(0f, 0f);
        widthCurve.AddKey(0.3f, 1f);
        widthCurve.AddKey(0.7f, 1f);
        widthCurve.AddKey(1f, 0f);
        lr.widthCurve = widthCurve;
        lr.widthMultiplier = windLineWidth;
        lr.sharedMaterial = _sharedWindMaterial;

        return new WindLine { lr = lr, direction = Vector3.right };
    }

    private void SpawnWindLine()
    {
        WindLine wl = AcquireWindLine();

        wl.phase = Random.Range(0f, Mathf.PI * 2f);
        wl.speed = Random.Range(2.5f, 4.5f);
        wl.amplitude = Random.Range(0.25f, 0.45f);
        wl.length = Random.Range(2.5f, 3.8f);
        wl.lifetime = Random.Range(0.8f, 1.2f);
        wl.age = 0f;
        wl.startPos = vfxSpawnPoint.position + new Vector3(0, Random.Range(-0.5f, 0.5f), 0);
        wl.direction = Vector3.right;

        _windLines.Add(wl);
        UpdateWindLineGeometry(wl);
    }

    private void UpdateWindLineGeometry(WindLine wl)
    {
        float lifeT = wl.age / wl.lifetime;
        float alpha = Mathf.Sin(lifeT * Mathf.PI) * 0.85f;

        for (int i = 0; i < WIND_LINE_SEGMENTS; i++)
        {
            float t = i / (float)(WIND_LINE_SEGMENTS - 1);
            float wave = -Mathf.Sin(t * Mathf.PI) * wl.amplitude;
            _positionBuffer[i] = wl.startPos + wl.direction * (t * wl.length) + Vector3.up * wave;
        }
        wl.lr.SetPositions(_positionBuffer);

        // Yeni Gradient / dizi üretmeden ortak nesneleri güncelle
        _scratchColorKeys[0] = new GradientColorKey(windColor, 0f);
        _scratchColorKeys[1] = new GradientColorKey(windColor, 1f);
        _scratchAlphaKeys[0] = new GradientAlphaKey(0f, 0f);
        _scratchAlphaKeys[1] = new GradientAlphaKey(alpha, 0.15f);
        _scratchAlphaKeys[2] = new GradientAlphaKey(alpha, 0.85f);
        _scratchAlphaKeys[3] = new GradientAlphaKey(0f, 1f);
        _scratchGradient.SetKeys(_scratchColorKeys, _scratchAlphaKeys);
        wl.lr.colorGradient = _scratchGradient;
    }
    #endregion
}