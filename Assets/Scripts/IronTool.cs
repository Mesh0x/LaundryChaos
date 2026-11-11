using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class IronTool : MonoBehaviour
{
    [Header("Hareket Hızları")]
    [SerializeField] private float baseFollowMouseSpeed = 26f;
    [SerializeField] private float autoGlideSpeed = 16f;
    [SerializeField] private float returnToRestSpeed = 12f;

    [Header("Görsel & Rotasyon")]
    [SerializeField] private Transform visualTransform;
    [SerializeField] private float restZRotation = -90f;
    [SerializeField] private float moveTiltAmount = 14f;

    [Header("Buhar Partikül Yönetimi")]
    [SerializeField] private ParticleSystem steamPS;
    [SerializeField] private float idleEmissionRate = 2f;
    [SerializeField] private float activeEmissionRate = 14f;
    [SerializeField] private int ironHitSteamBurst = 10;

    [Header("Ovma (Scrubbing / Ironing Wiggle) Ayarları")]
    [SerializeField] private float wiggleOffset = 0.2f;
    [SerializeField] private float wiggleFrequency = 24f;

    private int _mySlotIndex = 0;
    private bool _isDragging = false;
    private Camera _cam;
    private readonly HashSet<LaundryBomb> _ironedLaundries = new();

    private LaundryBomb _currentAutoTarget;
    private LaundryBomb _activePressingLaundry;
    private Coroutine _pressingCoroutine;
    private float _retargetTimer = 0f;

    private ParticleSystem.EmissionModule _emissionModule;

    private float EffectiveFollowSpeed
    {
        get
        {
            float bonus = 0f;
            if (SkillTreeGraphBuilder1.Instance != null)
            {
                bonus = SkillTreeGraphBuilder1.Instance.GetTotalCalculatedEffectValue(SkillData.SkillEffectType.IronSpeed);
            }
            else if (SkillTreeManager.Instance != null)
            {
                bonus = SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.IronSpeed);
            }
            return baseFollowMouseSpeed * (1f + bonus);
        }
    }

    private bool IsAutoIroningUnlocked
    {
        get
        {
            if (SkillTreeGraphBuilder1.Instance != null)
            {
                int lvl = SkillTreeGraphBuilder1.Instance.GetLevelByEffectType(SkillData.SkillEffectType.AutoIroning);
                if (lvl > 0) return true;
            }

            if (SkillTreeManager.Instance != null)
            {
                int lvl = SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.AutoIroning);
                if (lvl > 0) return true;
            }

            return false;
        }
    }

    private float RequiredPressDuration
    {
        get
        {
            int lvl = 0;
            if (SkillTreeGraphBuilder1.Instance != null)
            {
                lvl = SkillTreeGraphBuilder1.Instance.GetLevelByEffectType(SkillData.SkillEffectType.IronDuration);
            }
            else if (SkillTreeManager.Instance != null)
            {
                lvl = SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.IronDuration);
            }

            if (lvl <= 0) return 0.55f;
            if (lvl >= 5) return 0.0f;

            float[] durations = new float[] { 0.55f, 0.40f, 0.25f, 0.12f, 0.0f };
            return durations[Mathf.Clamp(lvl - 1, 0, durations.Length - 1)];
        }
    }

    private void Awake()
    {
        _cam = Camera.main;
        if (visualTransform == null) visualTransform = transform;

        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;

        if (steamPS != null)
        {
            _emissionModule = steamPS.emission;
            _emissionModule.enabled = true;
            _emissionModule.rateOverTime = idleEmissionRate;
            if (!steamPS.isPlaying) steamPS.Play();
        }

        Debug.Log($"<color=cyan>[IronTool Awake]</color> '{name}' uyandı! ActiveSelf: {gameObject.activeSelf}");
    }

    private void Start()
    {
        if (IroningZone.Instance != null)
        {
            _mySlotIndex = IroningZone.Instance.RegisterIron(this);
            transform.position = IroningZone.Instance.GetRestSlotPosition(_mySlotIndex);
            visualTransform.rotation = Quaternion.Euler(0f, 0f, restZRotation);
            Debug.Log($"<color=cyan>[IronTool Start]</color> '{name}' slot #{_mySlotIndex} olarak IroningZone'a kaydoldu.");
        }
        else
        {
            Debug.LogError($"<color=red>[IronTool Start]</color> '{name}' sahnede IroningZone.Instance BULAMADI!");
        }
    }

    // Obje kapanınca coroutine ölüyor ama referans null olmuyordu -> iron kalıcı kilitleniyordu.
    private void OnDisable()
    {
        _pressingCoroutine = null;
        _activePressingLaundry = null;
        _isDragging = false;
        _retargetTimer = 0f;

        if (_currentAutoTarget != null)
        {
            if (IroningZone.Instance != null)
            {
                IroningZone.Instance.ReleaseReservation(_currentAutoTarget, this);
            }
            _currentAutoTarget = null;
        }

        _ironedLaundries.Clear();
    }

    private void OnDestroy()
    {
        StopPressingRoutine();
        ReleaseAutoTarget();
        if (IroningZone.Instance != null)
        {
            IroningZone.Instance.UnregisterIron(this);
        }
    }

    private void Update()
    {
        if (_isDragging)
        {
            ReleaseAutoTarget();

            Vector3 mousePos = _cam.ScreenToWorldPoint(Input.mousePosition);
            mousePos.z = 0f;

            Vector3 prevPos = transform.position;
            transform.position = Vector3.Lerp(transform.position, mousePos, Time.deltaTime * EffectiveFollowSpeed);

            float deltaX = transform.position.x - prevPos.x;
            float targetZRot = -Mathf.Clamp(deltaX * 90f, -moveTiltAmount, moveTiltAmount);
            visualTransform.rotation = Quaternion.Lerp(visualTransform.rotation, Quaternion.Euler(0f, 0f, targetZRot), Time.deltaTime * 15f);

            if (Input.GetMouseButtonUp(0))
            {
                SetDragging(false);
            }
            return;
        }

        if (IsAutoIroningUnlocked)
        {
            HandleAutoIroning();
            return;
        }

        ReturnToRestSlot();
    }

    private void HandleAutoIroning()
    {
        if (_pressingCoroutine != null) return;
        if (IroningZone.Instance == null) { ReturnToRestSlot(); return; }

        // Hedef geçerli mi? (Artık sadece BAŞKA ütü rezerve ettiyse geçersiz)
        bool targetInvalid =
            _currentAutoTarget == null ||
            !IroningZone.Instance.IsLaundryValidForIroning(_currentAutoTarget, this) ||
            _ironedLaundries.Contains(_currentAutoTarget);

        if (targetInvalid)
        {
            ReleaseAutoTarget();

            _retargetTimer -= Time.deltaTime;
            if (_retargetTimer <= 0f)
            {
                _retargetTimer = Random.Range(0.15f, 0.25f);

                _ironedLaundries.RemoveWhere(l => l == null);

                _currentAutoTarget = IroningZone.Instance.RequestTargetLaundry(transform.position, this);

                if (_currentAutoTarget != null)
                {
                    Debug.Log($"<color=green>[IronTool #{_mySlotIndex}]</color> Hedefe kilitlendi: {_currentAutoTarget.name} | Konum: {_currentAutoTarget.transform.position}");
                }
            }
        }

        // Doğrudan hedefin dünya koordinatına süzül
        if (_currentAutoTarget != null)
        {
            Vector3 dest = _currentAutoTarget.transform.position;
            dest.z = 0f;

            Vector3 prevPos = transform.position;
            transform.position = Vector3.MoveTowards(transform.position, dest, autoGlideSpeed * Time.deltaTime);

            float deltaX = transform.position.x - prevPos.x;
            float targetZRot = -Mathf.Clamp(deltaX * 80f, -moveTiltAmount, moveTiltAmount);
            visualTransform.rotation = Quaternion.Lerp(visualTransform.rotation, Quaternion.Euler(0f, 0f, targetZRot), Time.deltaTime * 12f);

            if (steamPS != null) _emissionModule.rateOverTime = activeEmissionRate;

            // Çamaşırın üstüne vardığında ovma sürecini başlat
            if (((Vector2)transform.position - (Vector2)dest).sqrMagnitude < 0.15f)
            {
                StartPressingProcess(_currentAutoTarget);
            }
        }
        else
        {
            ReturnToRestSlot();
        }
    }

    private void StartPressingProcess(LaundryBomb laundry)
    {
        if (laundry == null || _ironedLaundries.Contains(laundry)) return;

        float duration = RequiredPressDuration;

        if (duration <= 0.001f)
        {
            CompleteIroning(laundry);
            return;
        }

        if (_pressingCoroutine == null)
        {
            _activePressingLaundry = laundry;
            _pressingCoroutine = StartCoroutine(ScrubbingWiggleRoutine(laundry, duration));
        }
    }

    private IEnumerator ScrubbingWiggleRoutine(LaundryBomb laundry, float duration)
    {
        Vector3 centerPos = laundry.transform.position;
        centerPos.z = 0f;
        float elapsed = 0f;

        if (steamPS != null) _emissionModule.rateOverTime = activeEmissionRate * 1.6f;

        while (elapsed < duration)
        {
            if (laundry == null || !laundry.gameObject.activeInHierarchy || _isDragging)
            {
                break;
            }

            elapsed += Time.deltaTime;
            float progress = elapsed * wiggleFrequency;

            float offsetX = Mathf.Sin(progress) * wiggleOffset;
            float offsetY = Mathf.Cos(progress * 0.85f) * (wiggleOffset * 0.65f);
            transform.position = centerPos + new Vector3(offsetX, offsetY, 0f);

            float tiltAngle = Mathf.Sin(progress) * 10f;
            visualTransform.rotation = Quaternion.Euler(0f, 0f, tiltAngle);

            yield return null;
        }

        _pressingCoroutine = null;
        _activePressingLaundry = null;

        if (laundry != null && !_isDragging)
        {
            CompleteIroning(laundry);
        }
    }

    private void CompleteIroning(LaundryBomb laundry)
    {
        if (laundry == null || _ironedLaundries.Contains(laundry)) return;

        if (!laundry.gameObject.activeInHierarchy)
        {
            laundry.gameObject.SetActive(true);
        }

        _ironedLaundries.Add(laundry);

        int qualityScore = 1;
        if (SkillTreeGraphBuilder1.Instance != null)
        {
            qualityScore = Mathf.Clamp(SkillTreeGraphBuilder1.Instance.GetLevelByEffectType(SkillData.SkillEffectType.IronQuality), 1, 5);
        }
        else if (SkillTreeManager.Instance != null)
        {
            qualityScore = Mathf.Clamp(SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.IronQuality), 1, 5);
        }

        laundry.ApplyIronQuality(qualityScore);

        if (steamPS != null) steamPS.Emit(ironHitSteamBurst);

        if (laundry == _currentAutoTarget)
        {
            _currentAutoTarget = null;
        }

        if (IroningZone.Instance != null)
        {
            IroningZone.Instance.OnLaundryIroned(laundry);
        }
    }

    private void StopPressingRoutine()
    {
        if (_pressingCoroutine != null)
        {
            StopCoroutine(_pressingCoroutine);
            _pressingCoroutine = null;
        }
        _activePressingLaundry = null;
    }

    private void ReturnToRestSlot()
    {
        StopPressingRoutine();

        if (IroningZone.Instance != null)
        {
            Vector3 restPos = IroningZone.Instance.GetRestSlotPosition(_mySlotIndex);
            transform.position = Vector3.MoveTowards(transform.position, restPos, returnToRestSpeed * Time.deltaTime);

            Quaternion targetRot = Quaternion.Euler(0f, 0f, restZRotation);
            visualTransform.rotation = Quaternion.Lerp(visualTransform.rotation, targetRot, Time.deltaTime * 10f);
        }

        if (steamPS != null) _emissionModule.rateOverTime = idleEmissionRate;
    }

    private void ReleaseAutoTarget()
    {
        StopPressingRoutine();

        if (_currentAutoTarget != null)
        {
            if (IroningZone.Instance != null)
            {
                IroningZone.Instance.ReleaseReservation(_currentAutoTarget, this);
            }
            _currentAutoTarget = null;
        }
    }

    private void OnMouseDown()
    {
        SetDragging(true);
    }

    private void SetDragging(bool state)
    {
        _isDragging = state;
        _ironedLaundries.Clear();
        StopPressingRoutine();

        if (steamPS != null)
        {
            _emissionModule.rateOverTime = state ? activeEmissionRate : idleEmissionRate;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent<LaundryBomb>(out var laundry))
        {
            if (!_ironedLaundries.Contains(laundry))
            {
                if (_isDragging || RequiredPressDuration <= 0.001f)
                {
                    CompleteIroning(laundry);
                }
                else if (_pressingCoroutine == null && laundry == _currentAutoTarget)
                {
                    StartPressingProcess(laundry);
                }
            }
        }
    }
}