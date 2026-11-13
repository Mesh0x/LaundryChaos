using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum LegArrivalAction
{
    None,
    OpenDoor,
    LoadCargo
}

public enum DoorTriggerMode { None, MetersFromStart, MetersBeforeEnd }

public enum TruckVisualMode { EightSprites, SingleSpriteRotate }

public enum SpriteFacing { Right, Up, Left, Down }

[Serializable]
public class TruckLeg
{
    public string name = "Leg";
    public SplineRoute route;
    public bool reverseTravel = false;
    public float speed = 5f;
    public LegArrivalAction onArrive = LegArrivalAction.None;

    [Header("Garaj Kapısı")]
    public DoorTriggerMode doorCloseMode = DoorTriggerMode.None;
    public float doorCloseDistance = 1.5f;
}

public class CargoTruck : MonoBehaviour
{
    public static CargoTruck Instance { get; private set; }

    [Header("Görsel Mod")]
    [Tooltip("EightSprites = 8 ayrı sprite. SingleSpriteRotate = tek sprite yöne göre döner")]
    [SerializeField] private TruckVisualMode visualMode = TruckVisualMode.EightSprites;

    [Header("Sprite Ayarları")]
    [SerializeField] private SpriteRenderer truckRenderer;

    [Header("Tek Sprite Modu")]
    [SerializeField] private Sprite singleClosedSprite;
    [Tooltip("Boşsa kapalı sprite kullanılır")]
    [SerializeField] private Sprite singleOpenSprite;
    [Tooltip("Sprite rotation 0'dayken nereye bakıyor")]
    [SerializeField] private SpriteFacing singleSpriteFacing = SpriteFacing.Right;
    [Tooltip("Dönüş yumuşatma hızı. Küçüldükçe daha yumuşak ama geç döner. 0 = anında")]
    [SerializeField] private float rotationSmoothing = 12f;
    [Tooltip("0 = tam akıcı dönüş. 45 = 8 yöne kademeli döner. Pixel art tırtıklanırsa 45 dene")]
    [SerializeField] private float snapRotationDegrees = 0f;

    [Header("8 Yön Sprite (Size = 8)")]
    [Tooltip("0 Yukarı, 1 Sağ-Yukarı, 2 Sağ, 3 Sağ-Aşağı, 4 Aşağı, 5 Sol-Aşağı, 6 Sol, 7 Sol-Yukarı (saat yönünde, burun o yöne bakar)")]
    [SerializeField] private Sprite[] closedSprites = new Sprite[8];
    [Tooltip("Kasa kapakları AÇIK halleri, aynı sıra. Boş bırakılan yönde kapalı sprite kullanılır")]
    [SerializeField] private Sprite[] openSprites = new Sprite[8];

    [Header("Yön Düzeltme (sadece 8 sprite modu)")]
    [Tooltip("Sağ ve sol ters görünüyorsa AÇ")]
    [SerializeField] private bool mirrorLeftRight = false;
    [Tooltip("Yukarı ve aşağı ters görünüyorsa AÇ")]
    [SerializeField] private bool mirrorUpDown = false;
    [Tooltip("Hepsi tam ters (180°) görünüyorsa AÇ")]
    [SerializeField] private bool invertDirection = false;
    [Tooltip("Sprite seçimini 45°'lik adımlarla kaydırır (0-7). Hepsi kayıksa kullan")]
    [SerializeField] private int sectorOffset = 0;

    [Header("Yön (iki mod için de geçerli)")]
    [Tooltip("Geri giden legde burun hareket yönüne baksın (kapalıysa burun içeri dönük geri çıkar)")]
    [SerializeField] private bool reverseLegsFaceMotion = false;
    [Tooltip("-1 = kapalı. 0-7: kamyonu o yöne bakıyormuş gibi sabitler, test için")]
    [SerializeField] private int debugForceSector = -1;

    [Header("Yön Geçişi")]
    [Tooltip("Dilim sınırında flip atmasın diye ekstra açı (derece). Küçük tut: 1-3 (8 sprite modu)")]
    [SerializeField] private float directionHysteresis = 2f;
    [Tooltip("Yönü spline üzerinde bu kadar ilerisine bakarak hesapla (metre)")]
    [SerializeField] private float lookAheadDistance = 0.4f;
    [Tooltip("Hız başına eklenen ekstra look-ahead. Hızlıyken sprite viraja daha erken girer")]
    [SerializeField] private float lookAheadSpeedFactor = 0.1f;
    [Tooltip("8 sprite modunda ara dilimlerden sırayla geçerken iki adım arası minimum süre (saniye)")]
    [SerializeField] private float sectorStepInterval = 0.07f;

    [Header("Rota Parçaları")]
    [SerializeField] private List<TruckLeg> legs = new List<TruckLeg>();

    [Header("Bekleme & Hızlanma")]
    [SerializeField] private float waitDuration = 30f;
    [SerializeField] private float gearChangePause = 0.3f;
    [SerializeField] private float acceleration = 4f;
    [SerializeField] private float deceleration = 6f;

    [Header("Ses & Partikül")]
    [SerializeField] private ParticleSystem exhaustSmokePS;
    [SerializeField] private AudioSource hornAudio;
    [SerializeField] private AudioSource engineAudio;
    [SerializeField] private AudioSource doorClackAudio;

    [Header("Kasa Bileşeni")]
    [Tooltip("Yükleme alanının başlangıçta aracın ALTINDA (0, -Y) durduğundan emin ol.")]
    [SerializeField] private TruckLoadingZone loadingZone;

    [Header("Squish (Paket girince / Kasa kapağı)")]
    [SerializeField] private float squishAmount = 0.15f;
    [SerializeField] private float squishDuration = 0.35f;
    [SerializeField] private float squishBounces = 2f;

    private bool _isReadyForLoading = false;
    private bool _isBusy = false;
    private bool _forceDepart = false;
    private int _accumulatedEarnings = 0;

    private float _fixedZ;
    private float _speed = 0f;
    private Vector3 _lastDir = Vector3.down;
    private int _sector = 4;        // ekranda gösterilen dilim (8 sprite modu)
    private int _targetSector = 4;  // yönün gerçekte işaret ettiği dilim (8 sprite modu)
    private float _lastStepTime = 0f;
    private float _smoothBearing = 180f; // tek sprite modu: 0=Yukarı, 90=Sağ, 180=Aşağı, 270=Sol
    private Rigidbody2D _rb;

    private Transform _squishTarget;
    private Vector3 _squishBaseScale;
    private Coroutine _squishRoutine;

    public bool IsReadyForLoading => _isReadyForLoading;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (truckRenderer == null) truckRenderer = GetComponent<SpriteRenderer>();
        if (loadingZone == null) loadingZone = GetComponentInChildren<TruckLoadingZone>();

        _fixedZ = transform.position.z;
        _squishTarget = truckRenderer != null ? truckRenderer.transform : transform;
        _squishBaseScale = _squishTarget.localScale;

        _rb = GetComponent<Rigidbody2D>();
        if (_rb != null && _rb.bodyType == RigidbodyType2D.Dynamic)
        {
            _rb.bodyType = RigidbodyType2D.Kinematic;
        }
    }

    private void Start()
    {
        UpdateTruckSprite(false, instant: true);
        if (CargoTruckManager.Instance != null && !CargoTruckManager.Instance.IsPurchased) return;
        StartTrip();
    }

    // Debug: Play modunda Debug Force Sector değişince görseli anında günceller
    private void Update()
    {
        if (debugForceSector >= 0)
            UpdateTruckSprite(_isReadyForLoading, instant: true);
    }

    [ContextMenu("Test: Kamyon Seferi Başlat")]
    public void StartTrip()
    {
        if (_isBusy || legs == null || legs.Count == 0) return;
        StartCoroutine(TripRoutine());
    }

    public void Depart()
    {
        if (_isReadyForLoading) _forceDepart = true;
    }

    private IEnumerator TripRoutine()
    {
        _isBusy = true;
        _isReadyForLoading = false;
        _forceDepart = false;
        _accumulatedEarnings = 0;
        _speed = 0f;

        if (legs.Count > 0 && legs[0].route != null)
        {
            ApplyPose(legs[0], 0f, isFirstSnap: true);
        }

        if (engineAudio != null) engineAudio.Play();
        if (exhaustSmokePS != null) exhaustSmokePS.Play();

        for (int i = 0; i < legs.Count; i++)
        {
            TruckLeg leg = legs[i];
            if (leg.route == null) continue;

            bool gearChange = (i + 1 < legs.Count) && legs[i + 1].reverseTravel != leg.reverseTravel;
            bool stopAtEnd = leg.onArrive != LegArrivalAction.None || gearChange;

            yield return RunLeg(leg, stopAtEnd);
            yield return HandleArrival(leg);

            if (gearChange) yield return new WaitForSeconds(gearChangePause);
        }

        _speed = 0f;

        float payoutMult = CargoTruckManager.Instance != null ? CargoTruckManager.Instance.GetPayoutMultiplier() : 0.60f;
        int finalPayout = Mathf.RoundToInt(_accumulatedEarnings * payoutMult * 1.25f);

        if (GameManager.Instance != null && finalPayout > 0)
        {
            GameManager.Instance.AddCashOnly(finalPayout);
        }

        if (loadingZone != null) loadingZone.ClearLoadedBoxes();

        if (exhaustSmokePS != null) exhaustSmokePS.Stop();
        if (engineAudio != null) engineAudio.Stop();

        float delayBeforeNext = CargoTruckManager.Instance != null ? CargoTruckManager.Instance.GetRespawnDelay() : 18f;
        yield return new WaitForSeconds(delayBeforeNext);

        _isBusy = false;
        StartTrip();
    }

    private IEnumerator RunLeg(TruckLeg leg, bool stopAtEnd)
    {
        float length = leg.route.TotalLength;
        float s = 0f;

        bool doorClosed = leg.doorCloseMode == DoorTriggerMode.None;
        float triggerPoint = float.MaxValue;

        if (leg.doorCloseMode == DoorTriggerMode.MetersFromStart)
            triggerPoint = leg.doorCloseDistance;
        else if (leg.doorCloseMode == DoorTriggerMode.MetersBeforeEnd)
            triggerPoint = Mathf.Max(0f, length - leg.doorCloseDistance);

        float speedMult = CargoTruckManager.Instance != null ? CargoTruckManager.Instance.GetSpeedMultiplier() : 1f;
        float maxSpeedForLeg = leg.speed * speedMult;

        while (s < length - 0.0005f)
        {
            float remaining = length - s;
            float desired = maxSpeedForLeg;

            if (stopAtEnd)
                desired = Mathf.Min(desired, Mathf.Sqrt(2f * deceleration * remaining));

            float rate = desired > _speed ? acceleration : deceleration;
            _speed = Mathf.MoveTowards(_speed, desired, rate * Time.deltaTime);

            float v = Mathf.Max(_speed, 0.2f);
            s += Mathf.Min(v * Time.deltaTime, remaining);

            ApplyPose(leg, s, isFirstSnap: false);

            if (!doorClosed && s >= triggerPoint)
            {
                doorClosed = true;
                CloseGarageDoor();
            }

            yield return null;
        }

        ApplyPose(leg, length, isFirstSnap: false);
        if (stopAtEnd) _speed = 0f;

        if (!doorClosed && leg.doorCloseMode != DoorTriggerMode.None)
            CloseGarageDoor();
    }

    private IEnumerator HandleArrival(TruckLeg leg)
    {
        switch (leg.onArrive)
        {
            case LegArrivalAction.OpenDoor:
                if (hornAudio != null) hornAudio.Play();

                bool autoDoor = CargoTruckManager.Instance != null && CargoTruckManager.Instance.HasAutoGarageDoor();
                if (autoDoor) yield return OpenGarageDoor(waitIfNoDoor: true);
                else
                {
                    if (GarageDoor.Instance != null) yield return new WaitUntil(() => GarageDoor.Instance.IsOpen);
                    else yield return new WaitForSeconds(0.6f);
                }
                break;

            case LegArrivalAction.LoadCargo:
                yield return LoadCargoRoutine();
                break;
        }
    }

    private IEnumerator LoadCargoRoutine()
    {
        if (doorClackAudio != null) doorClackAudio.Play();
        _isReadyForLoading = true;
        UpdateTruckSprite(true, instant: true);
        PlaySquish(squishAmount, squishDuration, squishBounces);

        if (exhaustSmokePS != null) exhaustSmokePS.Stop();
        if (engineAudio != null) engineAudio.Pause();

        float timer = 0f;
        while (timer < waitDuration && !_forceDepart)
        {
            if (loadingZone != null && loadingZone.IsFull) break;
            timer += Time.deltaTime;
            yield return null;
        }

        _isReadyForLoading = false;
        if (doorClackAudio != null) doorClackAudio.Play();
        UpdateTruckSprite(false, instant: true);
        PlaySquish(squishAmount, squishDuration, squishBounces);

        yield return new WaitForSeconds(0.4f);

        if (engineAudio != null) engineAudio.UnPause();
        if (exhaustSmokePS != null) exhaustSmokePS.Play();

        yield return OpenGarageDoor(waitIfNoDoor: false);
    }

    private IEnumerator OpenGarageDoor(bool waitIfNoDoor)
    {
        if (GarageDoor.Instance != null)
            yield return StartCoroutine(GarageDoor.Instance.OpenDoorRoutine());
        else if (waitIfNoDoor)
            yield return new WaitForSeconds(0.6f);
    }

    private void CloseGarageDoor()
    {
        if (GarageDoor.Instance != null)
            StartCoroutine(GarageDoor.Instance.CloseDoorRoutine());
    }

    private void ApplyPose(TruckLeg leg, float s, bool isFirstSnap)
    {
        float length = leg.route.TotalLength;
        float d = leg.reverseTravel ? length - s : s;

        Vector3 pos = leg.route.GetPointAtDistance(d);
        pos.z = _fixedZ;

        // Yön: spline'ın biraz ilerisinden (hızla birlikte artar)
        float look = lookAheadDistance + _speed * lookAheadSpeedFactor;
        float travelSign = leg.reverseTravel ? -1f : 1f;
        float dLook = Mathf.Clamp(d + travelSign * look, 0f, length);

        Vector3 splineDir = leg.route.GetDirectionAtDistance(dLook);
        splineDir.z = 0f;
        if (splineDir.sqrMagnitude < 1e-8f)
        {
            splineDir = leg.route.GetDirectionAtDistance(d);
            splineDir.z = 0f;
        }
        if (splineDir.sqrMagnitude < 1e-8f) splineDir = Vector3.right;

        // Varsayılan: geri giderken de burun spline'ın ileri yönüne bakar (burnu içeri dönük geri çıkar)
        // Reverse Legs Face Motion açıksa burun gerçek hareket yönüne bakar
        Vector3 visualDir = splineDir.normalized;
        if (leg.reverseTravel && reverseLegsFaceMotion)
            visualDir = -visualDir;

        if (visualDir.sqrMagnitude > 0.01f)
        {
            _lastDir = visualDir;
        }

        transform.position = pos;
        transform.rotation = Quaternion.identity;

        if (_rb != null)
        {
            _rb.position = new Vector2(pos.x, pos.y);
            _rb.rotation = 0f;
        }

        UpdateTruckSprite(_isReadyForLoading, instant: isFirstSnap);
    }

    // ------------------------------------------------------------------
    //  GÖRSEL GÜNCELLEME (moda göre)
    // ------------------------------------------------------------------

    private void UpdateTruckSprite(bool doorsOpen, bool instant)
    {
        if (truckRenderer == null) return;

        if (visualMode == TruckVisualMode.SingleSpriteRotate)
            UpdateSingleSprite(doorsOpen, instant);
        else
            UpdateEightSprites(doorsOpen, instant);
    }

    // ---------------- TEK SPRITE + ROTATION ----------------

    private void UpdateSingleSprite(bool doorsOpen, bool instant)
    {
        // Hedef pusula açısı: 0 = yukarı, 90 = sağ, 180 = aşağı, 270 = sol
        float targetBearing;
        if (debugForceSector >= 0)
        {
            targetBearing = (debugForceSector % 8) * 45f;
            instant = true;
        }
        else
        {
            targetBearing = Mathf.Atan2(_lastDir.x, _lastDir.y) * Mathf.Rad2Deg;
        }

        if (instant || rotationSmoothing <= 0.01f)
        {
            _smoothBearing = targetBearing;
        }
        else
        {
            float k = 1f - Mathf.Exp(-rotationSmoothing * Time.deltaTime);
            _smoothBearing = Mathf.LerpAngle(_smoothBearing, targetBearing, k);
        }
        _smoothBearing = Mathf.Repeat(_smoothBearing, 360f);

        // İstenirse açıyı kademelendir (45 = 8 yön)
        float shownBearing = _smoothBearing;
        if (snapRotationDegrees > 0.5f)
            shownBearing = Mathf.Repeat(Mathf.Round(_smoothBearing / snapRotationDegrees) * snapRotationDegrees, 360f);

        // Pusula açısı -> Unity Z rotasyonu (sprite'ın bakış yönü düşülür)
        float facingAngle = 0f;
        switch (singleSpriteFacing)
        {
            case SpriteFacing.Right: facingAngle = 0f; break;
            case SpriteFacing.Up: facingAngle = 90f; break;
            case SpriteFacing.Left: facingAngle = 180f; break;
            case SpriteFacing.Down: facingAngle = 270f; break;
        }
        float zRot = 90f - shownBearing - facingAngle;

        Sprite target = doorsOpen && singleOpenSprite != null ? singleOpenSprite : singleClosedSprite;
        if (target != null)
        {
            truckRenderer.sprite = target;
            truckRenderer.flipX = false;
        }

        truckRenderer.transform.rotation = Quaternion.Euler(0f, 0f, zRot);

        // Yükleme alanı 8 sprite moduyla aynı yöne bakar (dünya rotasyonu, parent'tan bağımsız)
        if (loadingZone != null)
        {
            loadingZone.transform.rotation = Quaternion.Euler(0f, 0f, shownBearing);
        }
    }

    // ---------------- 8 SPRITE ----------------

    private void UpdateEightSprites(bool doorsOpen, bool instant)
    {
        // Tek sprite modundan dönülürse rotasyonu sıfırla
        if (truckRenderer.transform.rotation != Quaternion.identity)
            truckRenderer.transform.rotation = Quaternion.identity;

        _sector = ComputeSector(instant);

        Sprite target = GetSprite(MapToSpriteIndex(_sector), doorsOpen);
        if (target != null)
        {
            truckRenderer.sprite = target;
            truckRenderer.flipX = false;
        }

        // Yükleme alanı ekrandaki sprite ile aynı dilimde döner
        if (loadingZone != null)
        {
            loadingZone.transform.localRotation = Quaternion.Euler(0f, 0f, _sector * 45f);
        }
    }

    // Yönün gerçekte işaret ettiği dilim (küçük histerezisli)
    private int ComputeTargetSector(bool instant)
    {
        float bearing = Mathf.Atan2(_lastDir.x, _lastDir.y) * Mathf.Rad2Deg;
        if (bearing < 0f) bearing += 360f;

        int nearest = Mathf.RoundToInt(bearing / 45f) % 8;
        if (instant) return nearest;

        float delta = Mathf.Abs(Mathf.DeltaAngle(_targetSector * 45f, bearing));
        if (delta > 22.5f + directionHysteresis)
            return nearest;

        return _targetSector;
    }

    // Ekrandaki dilim hedefe tek tek adım atarak ilerler: ara yönler hep görünür
    private int ComputeSector(bool instant)
    {
        if (debugForceSector >= 0)
        {
            _targetSector = debugForceSector % 8;
            _sector = _targetSector;
            return _sector;
        }

        _targetSector = ComputeTargetSector(instant);

        if (instant)
        {
            _lastStepTime = Time.time;
            return _targetSector;
        }

        if (_sector == _targetSector) return _sector;
        if (Time.time - _lastStepTime < sectorStepInterval) return _sector;

        // -4..3 arası en kısa yön farkı
        int diff = ((_targetSector - _sector + 4) % 8 + 8) % 8 - 4;

        if (diff == -4)
            _sector = _targetSector; // tam 180°: adım adım değil, direkt geç
        else
            _sector = (_sector + (diff > 0 ? 1 : -1) + 8) % 8;

        _lastStepTime = Time.time;
        return _sector;
    }

    private int MapToSpriteIndex(int sector)
    {
        int s = sector;

        if (mirrorLeftRight) s = (8 - s) % 8;       // sağ <-> sol
        if (mirrorUpDown) s = (4 - s + 8) % 8;      // yukarı <-> aşağı
        if (invertDirection) s += 4;                // 180° çevir
        s += sectorOffset;

        return ((s % 8) + 8) % 8;
    }

    private Sprite GetSprite(int index, bool doorsOpen)
    {
        Sprite closed = (closedSprites != null && index < closedSprites.Length) ? closedSprites[index] : null;
        if (!doorsOpen) return closed;

        Sprite open = (openSprites != null && index < openSprites.Length) ? openSprites[index] : null;
        return open != null ? open : closed;
    }

    // ------------------------------------------------------------------
    //  SQUISH
    // ------------------------------------------------------------------

    // TruckLoadingZone paket girince bunu çağırmalı
    public void OnBoxLoaded(int boxValue)
    {
        _accumulatedEarnings += boxValue;
        PlaySquish(squishAmount, squishDuration, squishBounces);
    }

    private void PlaySquish(float amount, float duration, float bounces)
    {
        if (_squishTarget == null) return;
        if (_squishRoutine != null) StopCoroutine(_squishRoutine);
        _squishTarget.localScale = _squishBaseScale;
        _squishRoutine = StartCoroutine(SquishRoutine(amount, duration, bounces));
    }

    private IEnumerator SquishRoutine(float amount, float duration, float bounces)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, duration);
            float k = Mathf.Clamp01(t);

            float wave = Mathf.Sin(k * Mathf.PI * 2f * bounces);
            float a = amount * wave * (1f - k);

            _squishTarget.localScale = new Vector3(
                _squishBaseScale.x * (1f + a),
                _squishBaseScale.y * (1f - a),
                _squishBaseScale.z);

            yield return null;
        }

        _squishTarget.localScale = _squishBaseScale;
        _squishRoutine = null;
    }
}