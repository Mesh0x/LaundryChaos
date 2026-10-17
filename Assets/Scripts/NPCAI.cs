using UnityEngine;

public class PatrolWorker : MonoBehaviour
{
    [Header("Patrol Positions (X Axis)")]
    [SerializeField] private float minX;
    [SerializeField] private float maxX;
    
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 2f;
    
    [Header("Animation Settings")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] walkFrames; // Inspector'dan 8 kareyi buraya sürükle
    [SerializeField] private float animationFps = 8f; 

    [Header("Art Asset Direction")]
    [SerializeField] private bool originalLookLeft = true; 

    private bool _movingRight = true;
    private float _animationTimer;
    private int _currentFrameIndex;
    private float _fixedY;

    private void Start()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        // Doğduğu andaki zemin Y'sini hafızaya alıp kilitliyoruz
        _fixedY = transform.position.y;

        _movingRight = (Random.value > 0.5f);
        moveSpeed = moveSpeed * Random.Range(0.85f, 1.15f);
        minX += Random.Range(-0.3f, 0.3f);
        maxX += Random.Range(-0.3f, 0.3f);
        
        if (animationFps > 0f)
        {
            _animationTimer = Random.Range(0f, 1f / animationFps);
        }

        if (walkFrames != null && walkFrames.Length > 0)
        {
            _currentFrameIndex = Random.Range(0, walkFrames.Length);
            if (spriteRenderer != null && walkFrames[_currentFrameIndex] != null)
            {
                spriteRenderer.sprite = walkFrames[_currentFrameIndex];
            }
        }
    }

    private void Update()
    {
        HandleAnimation();
    }

    // LateUpdate: Animator, Update ve Fizik hesapları bittikten SONRA en son çalışır
    private void LateUpdate()
    {
        HandleMovement();
    }

    private void HandleMovement()
    {
        Vector3 currentPos = transform.position;

        if (_movingRight)
        {
            currentPos.x += moveSpeed * Time.deltaTime;
            
            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = originalLookLeft;
            }

            if (currentPos.x >= maxX)
            {
                currentPos.x = maxX;
                _movingRight = false;
            }
        }
        else
        {
            currentPos.x -= moveSpeed * Time.deltaTime;
            
            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = !originalLookLeft;
            }

            if (currentPos.x <= minX)
            {
                currentPos.x = minX;
                _movingRight = true;
            }
        }

        // Y eksenini tavizsiz olarak zemin değerine eşitler
        currentPos.y = _fixedY;
        transform.position = currentPos;
    }

    private void HandleAnimation()
    {
        if (spriteRenderer == null || walkFrames == null || walkFrames.Length == 0 || animationFps <= 0f) return;

        _animationTimer += Time.deltaTime;

        float frameDuration = 1f / animationFps;
        if (_animationTimer >= frameDuration)
        {
            _animationTimer -= frameDuration;
            _currentFrameIndex = (_currentFrameIndex + 1) % walkFrames.Length;

            if (walkFrames[_currentFrameIndex] != null)
            {
                spriteRenderer.sprite = walkFrames[_currentFrameIndex];
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        float yPos = Application.isPlaying ? _fixedY : transform.position.y;
        Vector3 startLine = new Vector3(minX, yPos, transform.position.z);
        Vector3 endLine = new Vector3(maxX, yPos, transform.position.z);
        
        Gizmos.DrawLine(startLine, endLine);
        Gizmos.DrawSphere(startLine, 0.1f);
        Gizmos.DrawSphere(endLine, 0.1f);
    }
}