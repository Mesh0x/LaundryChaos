using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class SimpleSpriteAnimator : MonoBehaviour
{
    [Header("Sprite Dizisi")]
    [SerializeField] private Sprite[] animationFrames;

    [Header("Animasyon Ayarları")]
    [SerializeField] private float fps = 10f;
    [SerializeField] private bool loop = true;
    [SerializeField] private bool playOnAwake = false;

    private SpriteRenderer _spriteRenderer;
    private Sprite _defaultSprite;
    private Coroutine _animRoutine;
    private int _currentFrameIndex = 0;

    public bool IsPlaying => _animRoutine != null;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        if (_spriteRenderer != null)
        {
            _defaultSprite = _spriteRenderer.sprite;
        }
    }

    private void Start()
    {
        if (playOnAwake)
        {
            Play();
        }
    }

    /// <summary>
    /// Animasyonu başlatır.
    /// </summary>
    public void Play()
    {
        if (animationFrames == null || animationFrames.Length == 0) return;

        if (_animRoutine != null)
        {
            StopCoroutine(_animRoutine);
        }

        _animRoutine = StartCoroutine(AnimateRoutine());
    }

    /// <summary>
    /// Animasyonu durdurur ve varsayılan (boş/ilk) sprite'a geri döner.
    /// </summary>
    public void Stop(bool resetToDefaultSprite = true)
    {
        if (_animRoutine != null)
        {
            StopCoroutine(_animRoutine);
            _animRoutine = null;
        }

        if (resetToDefaultSprite && _spriteRenderer != null)
        {
            _spriteRenderer.sprite = _defaultSprite;
        }
    }

    private IEnumerator AnimateRoutine()
    {
        _currentFrameIndex = 0;
        float frameDelay = fps > 0f ? (1f / fps) : 0.1f;
        WaitForSeconds wait = new WaitForSeconds(frameDelay);

        while (true)
        {
            if (animationFrames[_currentFrameIndex] != null)
            {
                _spriteRenderer.sprite = animationFrames[_currentFrameIndex];
            }

            _currentFrameIndex++;

            if (_currentFrameIndex >= animationFrames.Length)
            {
                if (loop)
                {
                    _currentFrameIndex = 0;
                }
                else
                {
                    _animRoutine = null;
                    yield break;
                }
            }

            yield return wait;
        }
    }

    private void OnDisable()
    {
        Stop(false);
    }
}