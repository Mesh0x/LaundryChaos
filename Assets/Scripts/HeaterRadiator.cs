using UnityEngine;

public class HeaterRadiator : MonoBehaviour
{
    [Header("Görsel & Efekt")]
    [SerializeField] private ParticleSystem heatWavesPS;
    [SerializeField] private SpriteRenderer radiatorRenderer;
    [SerializeField] private Color heatedColor = new Color(1f, 0.65f, 0.5f, 1f);
    [SerializeField] private float colorTransitionSpeed = 1.8f; // Renk geçiş hızı

    private Color _originalColor = Color.white;
    private Color _targetColor;
    private bool _isHeated = false;

    private void Awake()
    {
        if (radiatorRenderer == null) radiatorRenderer = GetComponent<SpriteRenderer>();
        if (radiatorRenderer != null) _originalColor = radiatorRenderer.color;

        _targetColor = _originalColor;
        if (heatWavesPS != null) heatWavesPS.Stop();
    }

    private void Update()
    {
        if (radiatorRenderer == null) return;

        // Aniden değil, kademeli olarak renge yumuşak geçiş
        if (radiatorRenderer.color != _targetColor)
        {
            radiatorRenderer.color = Color.Lerp(radiatorRenderer.color, _targetColor, Time.deltaTime * colorTransitionSpeed);
        }
    }

    public void SetHeaterActive(bool isActive)
    {
        _isHeated = isActive;
        _targetColor = isActive ? heatedColor : _originalColor;

        if (heatWavesPS != null)
        {
            if (isActive && !heatWavesPS.isPlaying) heatWavesPS.Play();
            else if (!isActive && heatWavesPS.isPlaying) heatWavesPS.Stop();
        }
    }
}