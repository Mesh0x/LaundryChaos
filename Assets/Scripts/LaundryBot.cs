using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LaundryBot : MonoBehaviour
{
    public static readonly List<LaundryBomb> AllDirtyLaundries = new();
    public static readonly List<FloorPuddle> AllPuddles = new();

    private static readonly List<LaundryBot> ActiveBots = new();
    private static readonly HashSet<LaundryBomb> ClaimedTargets = new();
    private static readonly HashSet<FloorPuddle> ClaimedPuddles = new();

    [Header("Mesafe ve Hedef")]
    [SerializeField] private float reachDistance = 0.35f;
    [SerializeField] private Transform idlePoint;

    [Header("Bot Ayrışma (Separation) Ayarları")]
    [SerializeField] private float separationRadius = 0.55f;
    [SerializeField] private float separationWeight = 1.5f;

    [Header("Görsel ve Yön")]
    [SerializeField] private SpriteRenderer botRenderer;
    [SerializeField] private bool flipSpriteWithDirection = true;

    [Header("Göz Kırpma / Sprite Animasyonu")]
    [SerializeField] private Sprite[] blinkSprites;
    [SerializeField] private float animationFps = 4f;

    // Hedef bulunamazsa tekrar aramadan önce beklenecek süre
    private const float SEARCH_INTERVAL = 0.2f;
    private const float SEARCH_JITTER = 0.1f;

    // Frame başına BİR KERE hesaplanan ortak veriler (bot başına değil)
    private static int _stateFrame = -1;
    private static float _frameSpeed = 3.5f;
    private static bool _frameMopUnlocked;
    private static bool _frameMachinesHaveRoom = true;
    private static int _frameMaxCleaners = 1;

    private LaundryBomb _currentTarget;
    private FloorPuddle _targetPuddle;
    private Vector3 _startPosition;
    private Vector3 _idleOffset;
    private Coroutine _animationRoutine;
    private WaitForSeconds _blinkWait;

    private int _index;
    private float _nextLaundrySearchTime;
    private float _nextPuddleSearchTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        AllDirtyLaundries.Clear();
        AllPuddles.Clear();
        ActiveBots.Clear();
        ClaimedTargets.Clear();
        ClaimedPuddles.Clear();
        _stateFrame = -1;
    }

    private void Awake()
    {
        if (botRenderer == null)
            botRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        if (!ActiveBots.Contains(this)) ActiveBots.Add(this);
        _stateFrame = -1; // index'ler yeniden hesaplansın
        StartAnimationLoop();
    }

    private void OnDisable()
    {
        ReleaseCurrentTarget();
        ReleasePuddleTarget();
        ActiveBots.Remove(this);
        _stateFrame = -1;
        _animationRoutine = null;
    }

    private void Start()
    {
        _startPosition = transform.position;
        _idleOffset = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.15f, 0.15f), 0f);

        // Botlar aynı frame'de arama yapmasın diye başlangıçta dağıt
        _nextLaundrySearchTime = Time.time + Random.Range(0f, SEARCH_INTERVAL);
        _nextPuddleSearchTime = Time.time + Random.Range(0f, SEARCH_INTERVAL);
    }

    // Frame başına tek sefer: manager sorguları + bot index'leri
    private static void EnsureFrameState()
    {
        int frame = Time.frameCount;
        if (_stateFrame == frame) return;
        _stateFrame = frame;

        _frameSpeed = BotManager.Instance != null ? BotManager.Instance.CurrentMoveSpeed : 3.5f;

        _frameMopUnlocked = SkillTreeManager.Instance != null &&
            SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.BotMopCleaning) > 0;

        _frameMachinesHaveRoom = WashingMachineManager.Instance == null ||
            WashingMachineManager.Instance.HasAvailableSlot();

        int total = ActiveBots.Count;
        _frameMaxCleaners = Mathf.Clamp(Mathf.CeilToInt(total * 0.4f), 1, 2);

        for (int i = 0; i < total; i++)
        {
            ActiveBots[i]._index = i;
        }
    }

    private void Update()
    {
        EnsureFrameState();

        float currentSpeed = _frameSpeed;
        bool isMopUnlocked = _frameMopUnlocked;
        bool machinesHaveRoom = _frameMachinesHaveRoom;
        float now = Time.time;

        bool isDesignatedCleaner = isMopUnlocked && (_index < _frameMaxCleaners);
        bool forceAllClean = !machinesHaveRoom && isMopUnlocked;

        // 1. Temizlik
        if (forceAllClean || isDesignatedCleaner)
        {
            if (TryCleanPuddle(currentSpeed, now, true)) return;
        }

        // 2. Çamaşır Taşıma
        if (machinesHaveRoom)
        {
            if (_currentTarget == null || !_currentTarget.IsAvailableForBot)
            {
                ReleaseCurrentTarget();

                if (now >= _nextLaundrySearchTime)
                {
                    _currentTarget = FindBestAvailableLaundry();
                    if (_currentTarget == null)
                    {
                        _nextLaundrySearchTime = now + SEARCH_INTERVAL + Random.Range(0f, SEARCH_JITTER);
                    }
                }
            }

            if (_currentTarget != null)
            {
                ReleasePuddleTarget();
                MoveTowardsTarget(_currentTarget.transform.position, currentSpeed, true);

                if ((transform.position - _currentTarget.transform.position).sqrMagnitude <= reachDistance * reachDistance)
                {
                    if (_currentTarget.CollectByBot())
                    {
                        ReleaseCurrentTarget();
                    }
                }
                return;
            }
        }
        else
        {
            ReleaseCurrentTarget();
        }

        // 3. Yedek Çamur
        if (isMopUnlocked)
        {
            if (TryCleanPuddle(currentSpeed, now, false)) return;
        }

        // 4. Dinlenme
        ReleasePuddleTarget();
        ReleaseCurrentTarget();

        Vector3 restPos = (idlePoint != null ? idlePoint.position : _startPosition) + _idleOffset;
        if ((transform.position - restPos).sqrMagnitude > 0.25f * 0.25f)
        {
            MoveTowardsTarget(restPos, currentSpeed * 0.75f, false);
        }
    }

    // Çamur hedefi varsa/bulunursa ona gider. Hareket ettiyse true döner.
    private bool TryCleanPuddle(float currentSpeed, float now, bool releaseLaundryTarget)
    {
        if (_targetPuddle == null || _targetPuddle.CurrentHealth <= 0f)
        {
            ReleasePuddleTarget();

            if (now >= _nextPuddleSearchTime)
            {
                _targetPuddle = FindBestAvailablePuddle();
                if (_targetPuddle == null)
                {
                    _nextPuddleSearchTime = now + SEARCH_INTERVAL + Random.Range(0f, SEARCH_JITTER);
                }
            }
        }

        if (_targetPuddle == null) return false;

        if (releaseLaundryTarget) ReleaseCurrentTarget();

        MoveTowardsTarget(_targetPuddle.transform.position, currentSpeed * 0.95f, true);

        float reach = reachDistance * 1.3f;
        if ((transform.position - _targetPuddle.transform.position).sqrMagnitude <= reach * reach)
        {
            _targetPuddle.CleanTick(999f);
            ReleasePuddleTarget();
        }
        return true;
    }

    private void ReleaseCurrentTarget()
    {
        // Obje yok edilmiş olsa bile claim listesinden düşsün (Unity null kontrolü kullanılmıyor)
        if (!ReferenceEquals(_currentTarget, null))
        {
            ClaimedTargets.Remove(_currentTarget);
            _currentTarget = null;
        }
    }

    private void ReleasePuddleTarget()
    {
        if (!ReferenceEquals(_targetPuddle, null))
        {
            ClaimedPuddles.Remove(_targetPuddle);
            _targetPuddle = null;
        }
    }

    private void MoveTowardsTarget(Vector3 destination, float speed, bool applySeparation)
    {
        Vector3 targetPos = new Vector3(destination.x, destination.y, transform.position.z);
        Vector3 moveDir = (targetPos - transform.position).normalized;
        Vector3 finalDirection = moveDir;

        if (applySeparation)
        {
            Vector3 separationForce = ComputeSeparationForce();
            finalDirection = (moveDir + separationForce * separationWeight).normalized;
        }

        transform.position += finalDirection * (speed * Time.deltaTime);

        if (flipSpriteWithDirection && botRenderer != null)
        {
            float dirX = destination.x - transform.position.x;
            if (Mathf.Abs(dirX) > 0.08f)
            {
                botRenderer.flipX = dirX < 0f;
            }
        }
    }

    private Vector3 ComputeSeparationForce()
    {
        Vector3 push = Vector3.zero;
        int neighborCount = 0;
        Vector3 myPos = transform.position;
        float radiusSqr = separationRadius * separationRadius;

        for (int i = 0; i < ActiveBots.Count; i++)
        {
            LaundryBot other = ActiveBots[i];
            if (other == null || other == this) continue;

            Vector3 diff = myPos - other.transform.position;
            float sqr = diff.sqrMagnitude;

            // sqrt sadece komşu olan botlar için alınır
            if (sqr > 0.000001f && sqr < radiusSqr)
            {
                float dist = Mathf.Sqrt(sqr);
                push += (diff / dist) * (1f - (dist / separationRadius));
                neighborCount++;
            }
        }

        return neighborCount > 0 ? push.normalized : Vector3.zero;
    }

    private LaundryBomb FindBestAvailableLaundry()
    {
        LaundryBomb bestTarget = null;
        float minDistance = float.MaxValue;
        Vector3 pos = transform.position;

        for (int i = AllDirtyLaundries.Count - 1; i >= 0; i--)
        {
            LaundryBomb bomb = AllDirtyLaundries[i];
            if (bomb == null)
            {
                AllDirtyLaundries.RemoveAt(i);
                continue;
            }

            if (!bomb.IsAvailableForBot || ClaimedTargets.Contains(bomb)) continue;

            float dist = Vector3.SqrMagnitude(pos - bomb.transform.position);
            if (dist < minDistance)
            {
                minDistance = dist;
                bestTarget = bomb;
            }
        }

        if (bestTarget != null)
        {
            ClaimedTargets.Add(bestTarget);
        }

        return bestTarget;
    }

    private FloorPuddle FindBestAvailablePuddle()
    {
        FloorPuddle bestPuddle = null;
        float minDistance = float.MaxValue;
        Vector3 pos = transform.position;

        for (int i = AllPuddles.Count - 1; i >= 0; i--)
        {
            FloorPuddle p = AllPuddles[i];
            if (p == null)
            {
                AllPuddles.RemoveAt(i);
                continue;
            }

            if (p.CurrentHealth <= 0f || ClaimedPuddles.Contains(p)) continue;

            float dist = Vector3.SqrMagnitude(pos - p.transform.position);
            if (dist < minDistance)
            {
                minDistance = dist;
                bestPuddle = p;
            }
        }

        if (bestPuddle != null)
        {
            ClaimedPuddles.Add(bestPuddle);
        }

        return bestPuddle;
    }

    #region Animasyon
    private void StartAnimationLoop()
    {
        if (_animationRoutine != null) StopCoroutine(_animationRoutine);
        _animationRoutine = StartCoroutine(BlinkAnimationRoutine());
    }

    private IEnumerator BlinkAnimationRoutine()
    {
        if (botRenderer == null || blinkSprites == null || blinkSprites.Length == 0) yield break;

        int frameIndex = 0;
        float frameDuration = animationFps > 0f ? (1f / animationFps) : 0.25f;
        _blinkWait = new WaitForSeconds(frameDuration); // bir kere üret, döngüde tekrar kullan

        while (true)
        {
            if (blinkSprites[frameIndex] != null)
            {
                botRenderer.sprite = blinkSprites[frameIndex];
            }

            frameIndex = (frameIndex + 1) % blinkSprites.Length;
            yield return _blinkWait;
        }
    }
    #endregion

    public void SetIdlePoint(Transform point)
    {
        idlePoint = point;
    }
}