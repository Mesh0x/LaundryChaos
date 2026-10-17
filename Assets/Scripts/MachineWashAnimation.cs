using UnityEngine;

public class MachineWashAnimation : MonoBehaviour
{
    private Vector3 _originalScale;
    private bool _isWashing = false;
    
    [Header("Animation Settings")]
    [Tooltip("Sallantı/Büyüme hızı. Değer arttıkça makine daha hızlı titrer.")]
    [SerializeField] private float pulseSpeed = 15f;
    
    [Tooltip("Sallantının büyüklüğü. Değer arttıkça daha çok büyüyüp küçülür.")]
    [SerializeField] private float pulseIntensity = 0.08f;

    private void Start()
    {
        _originalScale = transform.localScale;
    }

    private void Update()
    {
        if (_isWashing)
        {
            // Sinüs dalgası kullanarak sürekli ve dengeli bir büyüme/küçülme efekti yaratıyoruz
            float wave = Mathf.Sin(Time.time * pulseSpeed) * pulseIntensity;
            
            transform.localScale = new Vector3(
                _originalScale.x + wave,
                _originalScale.y + wave,
                _originalScale.z
            );
        }
    }

    /// <summary>
    /// Makine yıkamaya başladığında tetiklenecek
    /// </summary>
    public void StartWashAnimation()
    {
        _isWashing = true;
    }

    /// <summary>
    /// Makine yıkamayı bitirdiğinde scale değerini eski haline döndürecek
    /// </summary>
    public void StopWashAnimation()
    {
        _isWashing = false;
        transform.localScale = _originalScale;
    }
}