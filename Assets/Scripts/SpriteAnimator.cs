using UnityEngine;
using System.Collections.Generic;
public class SpriteAnimator : MonoBehaviour
{
    [Header("Hedef Renderer (Boş bırakılırsa otomatik alır)")]
    [SerializeField] private SpriteRenderer targetRenderer;

    [Header("Animasyon Kareleri")]
    [SerializeField] private List<Sprite> frames = new List<Sprite>();

    [Header("Hız ve Oynatma Ayarları")]
    [Min(0.1f)]
    [SerializeField] private float fps = 12f;
    [SerializeField] private bool playOnEnable = true;
    [SerializeField] private bool loop = true;
    [SerializeField] private bool useUnscaledTime = false;

    private int _currentIndex;
    private float _timer;
    private bool _isPlaying;

    public bool IsPlaying => _isPlaying;
    public float Fps
    {
        get => fps;
        set => fps = Mathf.Max(0.1f, value);
    }

    private void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        if (playOnEnable)
            Play(resetToFirstFrame: true);
    }

    private void Update()
    {
        if (!_isPlaying || frames == null || frames.Count == 0 || targetRenderer == null)
            return;

        float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        float frameDuration = 1f / Mathf.Max(0.1f, fps);

        _timer += dt;
        while (_timer >= frameDuration)
        {
            _timer -= frameDuration;
            _currentIndex++;

            if (_currentIndex >= frames.Count)
            {
                if (loop)
                {
                    _currentIndex = 0;
                }
                else
                {
                    _currentIndex = frames.Count - 1;
                    _isPlaying = false;
                    ApplyFrame(_currentIndex);
                    return;
                }
            }

            ApplyFrame(_currentIndex);
        }
    }

    public void Play(bool resetToFirstFrame = false)
    {
        if (frames == null || frames.Count == 0) return;

        if (resetToFirstFrame)
        {
            _currentIndex = 0;
            _timer = 0f;
        }

        _isPlaying = true;
        ApplyFrame(_currentIndex);
    }

    public void Pause() => _isPlaying = false;

    public void Stop()
    {
        _isPlaying = false;
        _currentIndex = 0;
        _timer = 0f;
        ApplyFrame(0);
    }

    private void ApplyFrame(int index)
    {
        if (targetRenderer != null && frames != null && index >= 0 && index < frames.Count)
            targetRenderer.sprite = frames[index];
    }
}
