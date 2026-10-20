using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems; // UI kontrolü için eklendi

[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class MopTool : MonoBehaviour
{
    public static MopTool Instance { get; private set; }

    [Header("Mop & Silme Ayarları")]
    [Tooltip("Zemini silerken tarayacağı yarıçap")]
    [SerializeField] private float cleanRadius = 0.85f;
    [Tooltip("Saniyede uygulanan silme gücü")]
    [SerializeField] private float cleaningPowerPerSecond = 6f;
    [Tooltip("Lekelerin bulunduğu katman (Layer)")]
    [SerializeField] private LayerMask puddleLayer;

    [Header("Shader / Outline Parametreleri")]
    [SerializeField] private float activeOutlineSize = 2.5f;
    [SerializeField] private Color outlineColor = new Color(1f, 0.95f, 0.2f, 1f);

    [Header("Görsel Hareket / Juice")]
    [Tooltip("Elde tutulurken fareyi takip etme hızı")]
    [SerializeField] private float followSpeed = 25f;
    [Tooltip("Silme esnasında mopun sağa sola yatma açısı")]
    [SerializeField] private float sweepTiltAngle = 18f;

    [Header("Efekt & Ses")]
    [SerializeField] private ParticleSystem foamParticles;
    [SerializeField] private AudioSource mopAudioSource;

    private SpriteRenderer _sr;
    private Collider2D _mopCollider;
    private MaterialPropertyBlock _propBlock;
    private static readonly int OutlineSizeId = Shader.PropertyToID("_OutlineSize");
    private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");

    private bool _isEquipped = false;
    private Transform _homeParent;
    private Vector3 _homeLocalPos;
    private Quaternion _homeLocalRot;
    private Vector3 _homeLocalScale;

    private Camera _cam;
    private readonly Collider2D[] _hitBuffer = new Collider2D[16];
    private float _lastXPos;

    public bool IsEquipped => _isEquipped;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        _sr = GetComponent<SpriteRenderer>();
        _mopCollider = GetComponent<Collider2D>();
        _propBlock = new MaterialPropertyBlock();
        _cam = Camera.main;

        _homeParent = transform.parent;
        _homeLocalPos = transform.localPosition;
        _homeLocalRot = transform.localRotation;
        _homeLocalScale = transform.localScale;

        SetOutline(0f);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.J))
        {
            SpawnDebugPuddle();
        }

        if (!_isEquipped) return;

        // UI veya Skill Paneli açıkken imleci otomatik geri aç
        bool isOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (isOverUI)
        {
            if (!Cursor.visible) Cursor.visible = true;
            if (foamParticles != null && foamParticles.isPlaying) foamParticles.Stop();
            if (mopAudioSource != null && mopAudioSource.isPlaying) mopAudioSource.Stop();
            return; // UI üzerindeyken zemin silme ve takip askıya alınır
        }
        else
        {
            if (Cursor.visible) Cursor.visible = false;
        }

        if (Input.GetMouseButtonDown(1))
        {
            Unequip();
            return;
        }

        FollowPointerAndClean();
    }

    private void FollowPointerAndClean()
    {
        if (_cam == null) _cam = Camera.main;
        if (_cam == null) return;

        Vector3 mouseScreen = Input.mousePosition;
        Vector3 targetWorld = _cam.ScreenToWorldPoint(mouseScreen);
        targetWorld.z = 0f;

        transform.position = Vector3.Lerp(transform.position, targetWorld, Time.deltaTime * followSpeed);

        float deltaX = targetWorld.x - _lastXPos;
        float targetZRot = -Mathf.Clamp(deltaX * 14f, -sweepTiltAngle, sweepTiltAngle);
        transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.Euler(0f, 0f, targetZRot), Time.deltaTime * 15f);
        _lastXPos = targetWorld.x;

        bool isActivelyCleaning = Input.GetMouseButton(0) || Mathf.Abs(deltaX) > 0.015f;

        if (foamParticles != null)
        {
            if (isActivelyCleaning && !foamParticles.isPlaying) foamParticles.Play();
            else if (!isActivelyCleaning && foamParticles.isPlaying) foamParticles.Stop();
        }

        if (isActivelyCleaning)
        {
            CleanPuddlesAtPosition(transform.position);
        }
        else
        {
            if (mopAudioSource != null && mopAudioSource.isPlaying) mopAudioSource.Stop();
        }
    }

    private void CleanPuddlesAtPosition(Vector3 pos)
    {
        int count = Physics2D.OverlapCircleNonAlloc(pos, cleanRadius, _hitBuffer, puddleLayer);
        bool hitAny = false;

        for (int i = 0; i < count; i++)
        {
            if (_hitBuffer[i] != null && _hitBuffer[i].TryGetComponent<FloorPuddle>(out var puddle))
            {
                puddle.CleanTick(cleaningPowerPerSecond * Time.deltaTime);
                hitAny = true;
            }
        }

        if (mopAudioSource != null)
        {
            if (hitAny && !mopAudioSource.isPlaying) mopAudioSource.Play();
            else if (!hitAny && mopAudioSource.isPlaying && !Input.GetMouseButton(0)) mopAudioSource.Stop();
        }
    }

    public void Equip()
    {
        if (_isEquipped) return;
        _isEquipped = true;

        Cursor.visible = false;
        if (_mopCollider != null) _mopCollider.enabled = false;

        transform.SetParent(null);
        _sr.sortingOrder = 100;

        SetOutline(activeOutlineSize);

        if (_cam == null) _cam = Camera.main;
        if (_cam != null)
        {
            Vector3 mousePos = _cam.ScreenToWorldPoint(Input.mousePosition);
            mousePos.z = 0f;
            transform.position = mousePos;
            _lastXPos = mousePos.x;
        }
    }

    public void Unequip()
    {
        if (!_isEquipped) return;
        _isEquipped = false;

        Cursor.visible = true;
        SetOutline(0f);

        if (foamParticles != null && foamParticles.isPlaying) foamParticles.Stop();
        if (mopAudioSource != null && mopAudioSource.isPlaying) mopAudioSource.Stop();

        transform.SetParent(_homeParent);
        StopAllCoroutines();
        StartCoroutine(ReturnToHomeRoutine());
    }

    private IEnumerator ReturnToHomeRoutine()
    {
        float elapsed = 0f;
        float duration = 0.22f;

        Vector3 startPos = transform.localPosition;
        Quaternion startRot = transform.localRotation;
        Vector3 startScale = transform.localScale;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            transform.localPosition = Vector3.Lerp(startPos, _homeLocalPos, smoothT);
            transform.localRotation = Quaternion.Lerp(startRot, _homeLocalRot, smoothT);
            transform.localScale = Vector3.Lerp(startScale, _homeLocalScale, smoothT);
            yield return null;
        }

        transform.localPosition = _homeLocalPos;
        transform.localRotation = _homeLocalRot;
        transform.localScale = _homeLocalScale;
        _sr.sortingOrder = 5;

        if (_mopCollider != null) _mopCollider.enabled = true;
    }

    private void SetOutline(float size)
    {
        if (_sr == null) return;
        _sr.GetPropertyBlock(_propBlock);
        _propBlock.SetFloat(OutlineSizeId, size);
        _propBlock.SetColor(OutlineColorId, outlineColor);
        _sr.SetPropertyBlock(_propBlock);
    }

    private void SpawnDebugPuddle()
    {
        if (FloorDirtManager.Instance == null) return;

        Vector3 spawnPos;
        if (_cam != null)
        {
            spawnPos = _cam.ScreenToWorldPoint(Input.mousePosition);
            spawnPos.z = 0f;
        }
        else
        {
            spawnPos = new Vector3(Random.Range(-3f, 3f), Random.Range(-3f, 0f), 0f);
        }

        FloorPuddle.PuddleType randomType = (FloorPuddle.PuddleType)Random.Range(0, 4);
        FloorDirtManager.Instance.SpawnPuddle(spawnPos, randomType, 4f);
    }

    private void OnDisable()
    {
        Cursor.visible = true;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, cleanRadius);
    }
}