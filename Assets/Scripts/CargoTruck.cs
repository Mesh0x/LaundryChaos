using System;
using System.Collections;
using UnityEngine;

public class CargoTruck : MonoBehaviour
{
    public static CargoTruck Instance { get; private set; }

    [Header("Sprite Ayarları")]
    [SerializeField] private SpriteRenderer truckRenderer;
    [SerializeField] private Sprite doorsClosedSprite;
    [SerializeField] private Sprite doorsOpenSprite;
    [Tooltip("Sprite'ın burnu sağa bakıyorsa 0, yukarı bakıyorsa -90, aşağı bakıyorsa 90, sola bakıyorsa 180")]
    [SerializeField] private float spriteAngleOffset = 0f;

    [Header("Kıvrımlı Rota Sistemi")]
    [SerializeField] private SplineRoute mainRoute;

    [Header("Özel Bekleme Noktaları (Transform)")]
    [Tooltip("Arabanın kapının açılmasını bekleyeceği yer objesi (rotanın ORTASINDA bir yerde, kapının hemen önünde olmalı)")]
    [SerializeField] private Transform doorWaitPoint;
    [Tooltip("Odanın içinde son olarak park edeceği yer objesi")]
    [SerializeField] private Transform dockParkPoint;

    [Header("Gerçek Metrik Hızlar (m/sn)")]
    [SerializeField] private float driveInSpeed = 5.0f;
    [SerializeField] private float reverseOutSpeed = 4.0f;
    [SerializeField] private float waitDuration = 30f;

    [Header("Hızlanma / Frenleme")]
    [SerializeField] private float acceleration = 4f;
    [SerializeField] private float deceleration = 6f;
    [Tooltip("Dönüş takibi. 0 = anında, yüksek = hızlı takip, düşük = yumuşak ama kayar")]
    [SerializeField] private float rotationSharpness = 25f;

    [Header("Garaj Kapısı")]
    [Tooltip("Geri çıkarken kamyon kapı noktasından kaç metre uzaklaşınca kapı kapansın")]
    [SerializeField] private float doorCloseClearance = 3f;

    [Header("Ses & Partikül")]
    [SerializeField] private ParticleSystem exhaustSmokePS;
    [SerializeField] private AudioSource hornAudio;
    [SerializeField] private AudioSource engineAudio;
    [SerializeField] private AudioSource doorClackAudio;

    [Header("Kasa Bileşeni")]
    [SerializeField] private TruckLoadingZone loadingZone;

    [Header("Debug")]
    [SerializeField] private bool debugLog = true;

    private bool _isReadyForLoading = false;
    private bool _isBusy = false;
    private bool _forceDepart = false;
    private int _accumulatedEarnings = 0;

    private float _currentDistance = 0f;
    private float _fixedZ;
    private Rigidbody2D _rb;

    private bool _distancesReady = false;
    private float _doorWaitDist;
    private float _dockDist;
    private float _extLen;          // rota park noktasına ulaşmıyorsa düz uzatma uzunluğu
    private Vector3 _extStart;
    private Vector3 _extEnd;

    public bool IsReadyForLoading => _isReadyForLoading;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (truckRenderer == null) truckRenderer = GetComponent<SpriteRenderer>();
        if (loadingZone == null) loadingZone = GetComponentInChildren<TruckLoadingZone>();

        _fixedZ = transform.position.z;

        // Fizik motoru transform'u ezmesin
        _rb = GetComponent<Rigidbody2D>();
        if (_rb != null && _rb.bodyType == RigidbodyType2D.Dynamic)
        {
            Debug.LogWarning("[CargoTruck] Rigidbody2D Dynamic'ti, Kinematic'e çevirdim (yoksa transform'u eziyordu).", this);
            _rb.bodyType = RigidbodyType2D.Kinematic;
        }

        if (GetComponent<Animator>() != null)
            Debug.LogWarning("[CargoTruck] Kamyonda Animator var. Position/Rotation animasyonda keylenmişse hareketi ezer.", this);
    }

    private void Start()
    {
        SetTruckSprite(doorsClosedSprite);
        ComputeDistances();
        StartTrip();
    }

    /// <summary>
    /// Nokta rotanın kontrol noktalarından biriyse tam mesafesini kullanır (kesin),
    /// değilse rotaya en yakın noktayı bulur.
    /// </summary>
    private float ResolveDistance(Transform point)
    {
        int idx = mainRoute.controlPoints.IndexOf(point);
        if (idx >= 0) return mainRoute.GetDistanceAtControlPoint(idx);
        return mainRoute.GetClosestDistance(point.position);
    }

    private void ComputeDistances()
    {
        if (_distancesReady || mainRoute == null) return;

        float total = mainRoute.TotalLength;
        _doorWaitDist = total * 0.5f;
        _dockDist = total;

        if (doorWaitPoint != null) _doorWaitDist = ResolveDistance(doorWaitPoint);
        _extLen = 0f;
        if (dockParkPoint != null)
        {
            _dockDist = ResolveDistance(dockParkPoint);

            // Rota park noktasına ulaşmadan bitiyorsa: son noktadan park noktasına düz uzat
            _extStart = mainRoute.GetPointAtDistance(total);
            _extEnd = dockParkPoint.position;
            float gap = Vector2.Distance((Vector2)_extStart, (Vector2)_extEnd);
            if (_dockDist >= total - 0.05f && gap > 0.5f)
            {
                _extLen = gap;
                _dockDist = total + _extLen;
            }
        }
        _dockDist = Mathf.Max(_dockDist, _doorWaitDist);

        _distancesReady = true;

        Debug.Log($"[CargoTruck] Rota uzunluğu: {total:F2} m | Kapı: {_doorWaitDist:F2} m | Park: {_dockDist:F2} m | Uzatma: {_extLen:F2} m", this);

        if (debugLog)
        {
            var sb = new System.Text.StringBuilder("[CargoTruck] Kontrol noktaları (index: mesafe): ");
            for (int i = 0; i < mainRoute.controlPoints.Count; i++)
            {
                string tag = "";
                if (mainRoute.controlPoints[i] == doorWaitPoint) tag += " [KAPI]";
                if (mainRoute.controlPoints[i] == dockParkPoint) tag += " [PARK]";
                sb.Append($"{i}: {mainRoute.GetDistanceAtControlPoint(i):F1}{tag} | ");
            }
            Debug.Log(sb.ToString(), this);
        }

        if (total < 0.1f)
            Debug.LogError("[CargoTruck] Rota uzunluğu 0!", this);

        if (doorWaitPoint == null)
            Debug.LogWarning("[CargoTruck] doorWaitPoint atanmamış, rotanın yarısını kapı sayıyorum.", this);
        else if (Mathf.Abs(_dockDist - _doorWaitDist) < 0.5f)
            Debug.LogWarning("[CargoTruck] Kapı ve park noktası rotada AYNI yere düşüyor. doorWaitPoint'i kapının hemen önüne, rotanın üstüne/yanına taşı (Scene'de yeşil çizgiye yakın olmalı).", this);

        if (doorWaitPoint != null && doorWaitPoint.IsChildOf(transform))
            Debug.LogWarning("[CargoTruck] doorWaitPoint kamyonun child'ı.", this);
        if (dockParkPoint != null && dockParkPoint.IsChildOf(transform))
            Debug.LogWarning("[CargoTruck] dockParkPoint kamyonun child'ı.", this);
        if (mainRoute.transform.IsChildOf(transform))
            Debug.LogWarning("[CargoTruck] SplineRoute kamyonun child'ı.", this);
    }

    [ContextMenu("Test: Kamyon Seferi Başlat")]
    public void StartTrip()
    {
        if (_isBusy || mainRoute == null || mainRoute.controlPoints.Count < 2) return;
        ComputeDistances();
        if (mainRoute.TotalLength < 0.1f) return;
        StartCoroutine(SplineTripRoutine());
    }

    public void Depart()
    {
        if (_isReadyForLoading)
        {
            _forceDepart = true;
        }
    }

    private IEnumerator SplineTripRoutine()
    {
        _isBusy = true;
        _isReadyForLoading = false;
        _forceDepart = false;
        _accumulatedEarnings = 0;

        SetTruckSprite(doorsClosedSprite);

        _currentDistance = 0f;
        ApplyPose(_currentDistance, snapRotation: true);

        if (engineAudio != null) engineAudio.Play();
        if (exhaustSmokePS != null) exhaustSmokePS.Play();

        // AŞAMA 1: Garaj kapısına sürüş
        yield return MoveToDistance(_doorWaitDist, driveInSpeed, "Kapıya gidiş");

        if (hornAudio != null) hornAudio.Play();

        if (GarageDoor.Instance != null)
        {
            yield return StartCoroutine(GarageDoor.Instance.OpenDoorRoutine());
        }
        else
        {
            yield return new WaitForSeconds(0.6f);
        }

        // AŞAMA 2: Odaya / park noktasına gir
        yield return MoveToDistance(_dockDist, driveInSpeed * 0.8f, "Parka giriş");

        if (GarageDoor.Instance != null)
        {
            StartCoroutine(GarageDoor.Instance.CloseDoorRoutine());
        }

        // AŞAMA 3: Kapakları aç ve yükleme için bekle
        if (doorClackAudio != null) doorClackAudio.Play();
        SetTruckSprite(doorsOpenSprite);
        _isReadyForLoading = true;
        if (exhaustSmokePS != null) exhaustSmokePS.Stop();
        if (engineAudio != null) engineAudio.Pause();

        float timer = 0f;
        while (timer < waitDuration && !_forceDepart)
        {
            if (loadingZone != null && loadingZone.IsFull) break;
            timer += Time.deltaTime;
            yield return null;
        }

        // AŞAMA 4: Kapak kapat, garaj kapısı aç
        _isReadyForLoading = false;
        if (doorClackAudio != null) doorClackAudio.Play();
        SetTruckSprite(doorsClosedSprite);
        yield return new WaitForSeconds(0.4f);

        if (engineAudio != null) engineAudio.UnPause();
        if (exhaustSmokePS != null) exhaustSmokePS.Play();

        if (GarageDoor.Instance != null)
        {
            yield return StartCoroutine(GarageDoor.Instance.OpenDoorRoutine());
        }

        // AŞAMA 5: Aynı yay üzerinden geri geri çıkış
        bool doorClosedBehind = false;

        yield return MoveToDistance(0f, reverseOutSpeed, "Geri çıkış", onStep: d =>
        {
            if (!doorClosedBehind && d < _doorWaitDist - doorCloseClearance)
            {
                doorClosedBehind = true;
                if (GarageDoor.Instance != null)
                {
                    StartCoroutine(GarageDoor.Instance.CloseDoorRoutine());
                }
            }
        });

        if (!doorClosedBehind && GarageDoor.Instance != null)
        {
            StartCoroutine(GarageDoor.Instance.CloseDoorRoutine());
        }

        // AŞAMA 6: Ödül ver & temizle
        int finalPayout = Mathf.RoundToInt(_accumulatedEarnings * 1.25f);
        if (GameManager.Instance != null && finalPayout > 0)
        {
            GameManager.Instance.AddCashOnly(finalPayout);
        }

        if (loadingZone != null) loadingZone.ClearLoadedBoxes();

        if (exhaustSmokePS != null) exhaustSmokePS.Stop();
        if (engineAudio != null) engineAudio.Stop();

        yield return new WaitForSeconds(6f);
        _isBusy = false;
        StartTrip();
    }

    private IEnumerator MoveToDistance(float target, float maxSpeed, string label, Action<float> onStep = null)
    {
        const float minCreepSpeed = 0.2f;
        float speed = 0f;
        float dbgTimer = 0f;

        if (debugLog)
            Debug.Log($"[CargoTruck] {label}: {_currentDistance:F2} m -> {target:F2} m", this);

        while (!Mathf.Approximately(_currentDistance, target))
        {
            float remaining = Mathf.Abs(target - _currentDistance);
            float sign = Mathf.Sign(target - _currentDistance);

            float brakeSpeed = Mathf.Sqrt(2f * deceleration * remaining);
            float desired = Mathf.Min(maxSpeed, brakeSpeed);

            float rate = desired > speed ? acceleration : deceleration;
            speed = Mathf.MoveTowards(speed, desired, rate * Time.deltaTime);
            speed = Mathf.Max(speed, minCreepSpeed);

            float step = Mathf.Min(speed * Time.deltaTime, remaining);
            _currentDistance += sign * step;

            ApplyPose(_currentDistance, snapRotation: false);
            onStep?.Invoke(_currentDistance);

            if (debugLog)
            {
                dbgTimer += Time.deltaTime;
                if (dbgTimer >= 1f)
                {
                    dbgTimer = 0f;
                    Debug.Log($"[CargoTruck] {label} | mesafe: {_currentDistance:F2} m | hız: {speed:F2} | pos: {transform.position}", this);
                }
            }

            yield return null;
        }

        _currentDistance = target;
        ApplyPose(_currentDistance, snapRotation: false);

        if (debugLog)
            Debug.Log($"[CargoTruck] {label} bitti.", this);
    }

    private void ApplyPose(float distance, bool snapRotation)
    {
        if (mainRoute == null) return;

        Vector3 pos;
        Vector3 dir;
        float splineLen = mainRoute.TotalLength;

        if (_extLen > 0f && distance > splineLen)
        {
            float k0 = Mathf.Clamp01((distance - splineLen) / _extLen);
            pos = Vector3.Lerp(_extStart, _extEnd, k0);
            dir = _extEnd - _extStart;
        }
        else
        {
            pos = mainRoute.GetPointAtDistance(distance);
            dir = mainRoute.GetDirectionAtDistance(distance);
        }

        pos.z = _fixedZ;
        dir.z = 0f;
        if (dir.sqrMagnitude < 1e-8f) dir = Vector3.right;
        float targetAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + spriteAngleOffset;

        float finalAngle;
        if (snapRotation || rotationSharpness <= 0f)
        {
            finalAngle = targetAngle;
        }
        else
        {
            float k = 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime);
            finalAngle = Mathf.LerpAngle(transform.eulerAngles.z, targetAngle, k);
        }

        transform.position = pos;
        transform.rotation = Quaternion.Euler(0f, 0f, finalAngle);

        if (_rb != null)
        {
            _rb.position = new Vector2(pos.x, pos.y);
            _rb.rotation = finalAngle;
        }
    }

    private void SetTruckSprite(Sprite spr)
    {
        if (truckRenderer != null && spr != null)
        {
            truckRenderer.sprite = spr;
        }
    }

    public void OnBoxLoaded(int boxValue)
    {
        _accumulatedEarnings += boxValue;
    }
}