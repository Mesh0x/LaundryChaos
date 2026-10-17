using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LaundryBot : MonoBehaviour
{
    private static readonly List<LaundryBot> ActiveBots = new();
    private static readonly HashSet<LaundryBomb> ClaimedTargets = new();

    [Header("Mesafe ve Hedef")]
    [SerializeField] private float reachDistance = 0.25f;
    [SerializeField] private Transform idlePoint;

    [Header("Bot Ayrışma (Separation) Ayarları")]
    [Tooltip("Botların birbirine yaklaşabileceği minimum mesafe")]
    [SerializeField] private float separationRadius = 0.55f;
    [Tooltip("Birbirlerini itme gücü")]
    [SerializeField] private float separationWeight = 1.8f;

    [Header("Görsel ve Yön")]
    [SerializeField] private SpriteRenderer botRenderer;
    [SerializeField] private bool flipSpriteWithDirection = true;

    [Header("Göz Kırpma / Sprite Animasyonu")]
    [SerializeField] private Sprite[] blinkSprites;
    [SerializeField] private float animationFps = 4f;

    private LaundryBomb _currentTarget;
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
        ActiveBots.Remove(this);
    }

    private void Start()
    {
        _startPosition = transform.position;
        _idleOffset = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.2f, 0.2f), 0f);

        if (botRenderer == null)
            botRenderer = GetComponent<SpriteRenderer>();

        StartAnimationLoop();
    }

    private void Update()
    {
        if (_currentTarget == null || !_currentTarget.IsAvailableForBot)
        {
            ReleaseCurrentTarget();
            _currentTarget = FindBestAvailableLaundry();
        }

        float currentSpeed = BotManager.Instance != null ? BotManager.Instance.CurrentMoveSpeed : 3.5f;

        if (_currentTarget != null)
        {
            MoveTowardsTarget(_currentTarget.transform.position, currentSpeed);

            if (Vector3.Distance(transform.position, _currentTarget.transform.position) <= reachDistance)
            {
                if (_currentTarget.CollectByBot())
                {
                    ReleaseCurrentTarget();
                }
            }
        }
        else
        {
            Vector3 restPos = (idlePoint != null ? idlePoint.position : _startPosition) + _idleOffset;
            if (Vector3.Distance(transform.position, restPos) > 0.1f)
            {
                MoveTowardsTarget(restPos, currentSpeed);
            }
        }
    }

    private void ReleaseCurrentTarget()
    {
        if (_currentTarget != null)
        {
            ClaimedTargets.Remove(_currentTarget);
            _currentTarget = null;
        }
    }

    private void MoveTowardsTarget(Vector3 destination, float speed)
    {
        Vector3 targetPos = new Vector3(destination.x, destination.y, transform.position.z);
        Vector3 moveDir = (targetPos - transform.position).normalized;

        Vector3 separationForce = ComputeSeparationForce();
        Vector3 finalDirection = (moveDir + separationForce * separationWeight).normalized;

        transform.position += finalDirection * speed * Time.deltaTime;

        if (flipSpriteWithDirection && botRenderer != null)
        {
            float dirX = destination.x - transform.position.x;
            if (Mathf.Abs(dirX) > 0.05f)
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