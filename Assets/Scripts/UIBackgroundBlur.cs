using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class UIBackgroundBlur : MonoBehaviour
{
    [Header("Blur Ayarları")]
    [Range(1, 4)] public int downsample = 2; // 2 veya 4: Resmi küçülterek doğal yumuşaklık ve devasa performans sağlar
    [Range(1, 6)] public int iterations = 3;  // Blur tekrar sayısı
    [Range(0.5f, 5f)] public float blurSize = 2.0f;

    [Header("Koyu Ton")]
    public Color tintColor = new Color(0.1f, 0.1f, 0.1f, 0.7f); // Arkadaki görüntüyü karartma rengi

    private RawImage _rawImage;
    private RenderTexture _blurredTexture;
    private Material _blurMaterial;

    private static readonly int BlurOffsets = Shader.PropertyToID("_Offsets");

    private void Awake()
    {
        _rawImage = GetComponent<RawImage>();
        _rawImage.color = tintColor;

        // Dahili basit 4-tap blur shader'ı (ayrı shader dosyası açmana gerek kalmaz)
        Shader shader = Shader.Find("Hidden/UIBlurCore");
        if (shader == null)
        {
            shader = Shader.Find("UI/Default");
        }
        _blurMaterial = new Material(Shader.Find("Hidden/FastKawaseBlur"));
    }

    private void OnEnable()
    {
        CaptureAndBlur();
    }

    private void OnDisable()
    {
        ReleaseTexture();
    }

    public void CaptureAndBlur()
    {
        Camera targetCam = Camera.main;
        if (targetCam == null) return;

        ReleaseTexture();

        int width = Screen.width >> downsample;
        int height = Screen.height >> downsample;

        RenderTexture source = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
        RenderTexture destination = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);

        // Kameranın mevcut görüntüsünü al
        RenderTexture currentRT = RenderTexture.active;
        RenderTexture camRT = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
        
        targetCam.targetTexture = camRT;
        targetCam.Render();
        targetCam.targetTexture = null;

        Graphics.Blit(camRT, source);
        RenderTexture.ReleaseTemporary(camRT);

        // Çoklu geçişli (Kawase) Blur döngüsü
        for (int i = 0; i < iterations; i++)
        {
            float offset = (i * blurSize) + 1.0f;
            _blurMaterial.SetVector(BlurOffsets, new Vector4(offset / width, offset / height, 0, 0));

            Graphics.Blit(source, destination, _blurMaterial);

            // Ping-pong buffer takası
            RenderTexture temp = source;
            source = destination;
            destination = temp;
        }

        _blurredTexture = source;
        RenderTexture.ReleaseTemporary(destination);
        RenderTexture.active = currentRT;

        _rawImage.texture = _blurredTexture;
    }

    private void ReleaseTexture()
    {
        if (_blurredTexture != null)
        {
            RenderTexture.ReleaseTemporary(_blurredTexture);
            _blurredTexture = null;
        }
    }

    private void OnDestroy()
    {
        ReleaseTexture();
        if (_blurMaterial != null) Destroy(_blurMaterial);
    }
}