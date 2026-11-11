using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class UIBackgroundBlur : MonoBehaviour
{
    [Header("Blur Ayarları")]
    [Range(1, 4)] public int downsample = 3; 
    [Range(1, 4)] public int iterations = 2; 
    [Range(0.5f, 5f)] public float blurSize = 1.8f;

    [Header("Koyu Ton")]
    public Color tintColor = new Color(0.1f, 0.1f, 0.1f, 0.7f);

    private RawImage _rawImage;
    private RenderTexture _blurredTexture;
    private Material _blurMaterial;

    private static readonly int BlurOffsets = Shader.PropertyToID("_Offsets");

    private void Awake()
    {
        _rawImage = GetComponent<RawImage>();
        _rawImage.color = tintColor;

        Shader shader = Shader.Find("Hidden/FastKawaseBlur");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        _blurMaterial = new Material(shader);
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
        ReleaseTexture();

        int width = Mathf.Max(64, Screen.width >> downsample);
        int height = Mathf.Max(64, Screen.height >> downsample);

        RenderTexture source = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
        RenderTexture destination = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);

        Graphics.Blit(null, source);

        for (int i = 0; i < iterations; i++)
        {
            float offset = (i * blurSize) + 1.0f;
            _blurMaterial.SetVector(BlurOffsets, new Vector4(offset / width, offset / height, 0, 0));

            Graphics.Blit(source, destination, _blurMaterial);

            RenderTexture temp = source;
            source = destination;
            destination = temp;
        }

        _blurredTexture = source;
        RenderTexture.ReleaseTemporary(destination);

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