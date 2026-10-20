using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LaundryBot : MonoBehaviour
{
    private static readonly List<LaundryBot> ActiveBots = new();
    private static readonly HashSet<LaundryBomb> ClaimedTargets = new();
    private static readonly HashSet<FloorPuddle> ClaimedPuddles = new();

    [Header("Mesafe ve Hedef")]
    [SerializeField] private float reachDistance = 0.35f;
    [SerializeField] private Transform idlePoint;

    [Header("Bot Ayrışma (Separation) Ayarları")]
    [Tooltip("Botların birbirine yaklaşabileceği minimum mesafe")]
    [SerializeField] private float separationRadius = 0.55f;
    [Tooltip("Birbirlerini itme gücü")]
    [SerializeField] private float separationWeight = 1.5f;

    [Header("Görsel ve Yön")]
    [SerializeField] private SpriteRenderer botRenderer;
    [SerializeField] private bool flipSpriteWithDirection = true;

    [Header("Göz Kırpma / Sprite Animasyonu")]
    [SerializeField] private Sprite[] blinkSprites;
    [SerializeField] private float animationFps = 4f;

    private LaundryBomb _currentTarget;
    private FloorPuddle _targetPuddle;
    private Vector3 _startPosition;
    private Vector3 _idleOffset;
    private Coroutine _animationRoutine;

    private void OnEnable()
    {
        if (!ActiveBots.Contains(this)) ActiveBots.Add(this);
    }

    private void OnDisable()
    {
        ReleaseCurrentTarget();
        ReleasePuddleTarget();
        ActiveBots.Remove(this);
    }

    private void Start()
    {
        _startPosition = transform.position;
        _idleOffset = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.15f, 0.15f), 0f);

        if (botRenderer == null)
            botRenderer = GetComponent<SpriteRenderer>();

        StartAnimationLoop();
    }

    private void Update()
    {
        float currentSpeed = BotManager.Instance != null ? BotManager.Instance.CurrentMoveSpeed : 3.5f;
        bool isMopUnlocked = IsBotMopUnlocked();
        bool machinesHaveRoom = CanMachinesAcceptLaundry();

        // --- GÖREV DAĞILIMI (ROLE QUOTA) MANTIĞI ---
        // Sahadaki bot index'ine göre dinamik temizlikçi belirleme:
        // Bot sayısı 1 ise: Çamur varsa temizler, çamaşır varsa taşır.
        // Bot sayısı 2-3 ise: 1 tanesi sabit temizlikçi olur.
        // Bot sayısı 4-5 ise: En fazla 2 tanesi temizlikçi olur, hepsi çamura hücum etmez!
        int myIndex = ActiveBots.IndexOf(this);
        int totalBots = ActiveBots.Count;
        int maxCleaners = Mathf.Clamp(Mathf.CeilToInt(totalBots * 0.4f), 1, 2);

        // Bu bot atanmış bir temizlikçi mi?
        bool isDesignatedCleaner = isMopUnlocked && (myIndex < maxCleaners);

        // Eğer makineler tamamen doluysa BÜTÜN botlar çamura yardıma koşar
        bool forceAllClean = !machinesHaveRoom && isMopUnlocked;

        // 1. KONTROL: ÇAMUR TEMİZLİĞİ
        // Bot özel temizlikçiyse VEYA makineler tıkalıysa, yerdeki çamaşır sayısına bakılmaksızın çamur arar
        if (forceAllClean || isDesignatedCleaner)
        {
            if (_targetPuddle == null || _targetPuddle.CurrentHealth <= 0f)
            {
                ReleasePuddleTarget();
                _targetPuddle = FindBestAvailablePuddle();
            }

            if (_targetPuddle != null)
            {
                // Çamaşır hedefini iptal et
                ReleaseCurrentTarget();

                MoveTowardsTarget(_targetPuddle.transform.position, currentSpeed * 0.95f, true);

                if (Vector3.Distance(transform.position, _targetPuddle.transform.position) <= reachDistance * 1.3f)
                {
                    // Tek dokunuşta anında sil
                    _targetPuddle.CleanTick(999f);
                    ReleasePuddleTarget();
                }
                return;
            }
        }

        // 2. KONTROL: ÇAMAŞIR TAŞIMA (Makinelerde yer varsa)
        // Temizlikçi bot bile olsa sahnede temizlenecek çamur kalmadıysa boş durmaz, çamaşır taşır
        if (machinesHaveRoom)
        {
            if (_currentTarget == null || !_currentTarget.IsAvailableForBot)
            {
                ReleaseCurrentTarget();
                _currentTarget = FindBestAvailableLaundry();
            }

            if (_currentTarget != null)
            {
                ReleasePuddleTarget();
                MoveTowardsTarget(_currentTarget.transform.position, currentSpeed, true);

                if (Vector3.Distance(transform.position, _currentTarget.transform.position) <= reachDistance)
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

        // 3. KONTROL: YEDEK ÇAMUR TARAMASI
        // Çamaşır taşımakla görevli botlar taşınacak çamaşır bulamazsa yine çamur silmeye yardım eder
        if (isMopUnlocked)
        {
            if (_targetPuddle == null || _targetPuddle.CurrentHealth <= 0f)
            {
                ReleasePuddleTarget();
                _targetPuddle = FindBestAvailablePuddle();
            }

            if (_targetPuddle != null)
            {
                MoveTowardsTarget(_targetPuddle.transform.position, currentSpeed * 0.95f, true);

                if (Vector3.Distance(transform.position, _targetPuddle.transform.position) <= reachDistance * 1.3f)
                {
                    _targetPuddle.CleanTick(999f);
                    ReleasePuddleTarget();
                }
                return;
            }
        }

        // 4. KONTROL: HİÇBİR İŞ YOKSA DİNLENME NOKTASI (Titremesiz)
        ReleasePuddleTarget();
        ReleaseCurrentTarget();

        Vector3 restPos = (idlePoint != null ? idlePoint.position : _startPosition) + _idleOffset;
        if (Vector3.Distance(transform.position, restPos) > 0.25f)
        {
            MoveTowardsTarget(restPos, currentSpeed * 0.75f, false);
        }
    }

    private bool CanMachinesAcceptLaundry()
    {
        if (WashingMachineManager.Instance != null)
        {
            return WashingMachineManager.Instance.HasAvailableSlot();
        }
        return true;
    }

    private bool IsBotMopUnlocked()
    {
        if (SkillTreeManager.Instance != null)
        {
            return SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.BotMopCleaning) > 0;
        }
        else if (SkillTreeGraphBuilder1.Instance != null)
        {
            return SkillTreeGraphBuilder1.Instance.GetTotalCalculatedEffectValue(SkillData.SkillEffectType.BotMopCleaning) > 0f;
        }
        return false;
    }

    private void ReleaseCurrentTarget()
    {
        if (_currentTarget != null)
        {
            ClaimedTargets.Remove(_currentTarget);
            _currentTarget = null;
        }
    }

    private void ReleasePuddleTarget()
    {
        if (_targetPuddle != null)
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

        transform.position += finalDirection * speed * Time.deltaTime;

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

        for (int i = 0; i < ActiveBots.Count; i++)
        {
            LaundryBot other = ActiveBots[i];
            if (other == null || other == this) continue;

            float dist = Vector3.Distance(transform.position, other.transform.position);
            if (dist > 0.001f && dist < separationRadius)
            {
                Vector3 away = (transform.position - other.transform.position).normalized;
                push += away * (1f - (dist / separationRadius));
                neighborCount++;
            }
        }

        return neighborCount > 0 ? push.normalized : Vector3.zero;
    }

    private LaundryBomb FindBestAvailableLaundry()
    {
        LaundryBomb[] allBombs = FindObjectsByType<LaundryBomb>(FindObjectsSortMode.None);
        LaundryBomb bestTarget = null;
        float minDistance = float.MaxValue;

        for (int i = 0; i < allBombs.Length; i++)
        {
            LaundryBomb bomb = allBombs[i];
            if (bomb == null || !bomb.IsAvailableForBot || ClaimedTargets.Contains(bomb)) continue;

            float dist = Vector3.Distance(transform.position, bomb.transform.position);
            if (dist < minDistance)
            {
                minDistance = dist;
                bestTarget = bomb;
            }
        }

        if (bestTarget == null)
        {
            for (int i = 0; i < allBombs.Length; i++)
            {
                LaundryBomb bomb = allBombs[i];
                if (bomb == null || !bomb.IsAvailableForBot) continue;

                float dist = Vector3.Distance(transform.position, bomb.transform.position);
                if (dist < minDistance)
                {
                    minDistance = dist;
                    bestTarget = bomb;
                }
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
        FloorPuddle[] allPuddles = FindObjectsByType<FloorPuddle>(FindObjectsSortMode.None);
        FloorPuddle bestPuddle = null;
        float minDistance = float.MaxValue;

        for (int i = 0; i < allPuddles.Length; i++)
        {
            FloorPuddle p = allPuddles[i];
            if (p == null || p.CurrentHealth <= 0f || ClaimedPuddles.Contains(p)) continue;

            float dist = Vector3.Distance(transform.position, p.transform.position);
            if (dist < minDistance)
            {
                minDistance = dist;
                bestPuddle = p;
            }
        }

        if (bestPuddle == null)
        {
            for (int i = 0; i < allPuddles.Length; i++)
            {
                FloorPuddle p = allPuddles[i];
                if (p == null || p.CurrentHealth <= 0f) continue;

                float dist = Vector3.Distance(transform.position, p.transform.position);
                if (dist < minDistance)
                {
                    minDistance = dist;
                    bestPuddle = p;
                }
            }
        }

        if (bestPuddle != null)
        {
            ClaimedPuddles.Add(bestPuddle);
        }

        return bestPuddle;
    }

    #region Animasyon Döngüsü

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

        while (true)
        {
            if (blinkSprites[frameIndex] != null)
            {
                botRenderer.sprite = blinkSprites[frameIndex];
            }

            frameIndex = (frameIndex + 1) % blinkSprites.Length;
            yield return new WaitForSeconds(frameDuration);
        }
    }

    #endregion

    public void SetIdlePoint(Transform point)
    {
        idlePoint = point;
    }
}