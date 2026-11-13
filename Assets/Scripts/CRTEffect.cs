using UnityEngine;

[ExecuteInEditMode]
[RequireComponent(typeof(Camera))]
public class CRTEffect : MonoBehaviour
{
    public Shader crtShader;
    
    [Range(0.0f, 0.08f)] public float curvature = 0.025f;
    [Range(0.1f, 1.0f)] public float vignette = 0.35f;
    [Tooltip("Köşeler en fazla bu oranda kararır. 1 = vignette yok, 0 = eski davranış (köşeler tam siyah)")]
    [Range(0.0f, 1.0f)] public float vignetteFloor = 0.5f;
    public float scanlineCount = 360f;
    [Range(0.0f, 0.15f)] public float scanlineIntensity = 0.04f;
    [Tooltip("Koyu alanlar tam siyah olmasın")]
    [Range(0.0f, 0.1f)] public float blackLevel = 0.012f;
    [Tooltip("Renk basamaklamayı gamma uzayında yap (koyu alanlar ezilmesin)")]
    public bool posterizeInGamma = true;

    private Material crtMaterial;

    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (crtShader == null)
        {
            Graphics.Blit(source, destination);
            return;
        }

        if (crtMaterial == null || crtMaterial.shader != crtShader)
        {
            crtMaterial = new Material(crtShader);
        }

        crtMaterial.SetFloat("_Curvature", curvature);
        crtMaterial.SetFloat("_Vignette", vignette);
        crtMaterial.SetFloat("_VignetteFloor", vignetteFloor);
        crtMaterial.SetFloat("_ScanlineCount", scanlineCount);
        crtMaterial.SetFloat("_ScanlineIntensity", scanlineIntensity);
        crtMaterial.SetFloat("_BlackLevel", blackLevel);
        crtMaterial.SetFloat("_PosterizeInGamma", posterizeInGamma ? 1f : 0f);

        Graphics.Blit(source, destination, crtMaterial);
    }

    void OnDisable()
    {
        if (crtMaterial != null)
        {
            DestroyImmediate(crtMaterial);
        }
    }
}