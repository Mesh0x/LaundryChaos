using UnityEngine;

[ExecuteInEditMode]
[RequireComponent(typeof(Camera))]
public class CRTEffect : MonoBehaviour
{
    public Shader crtShader;
    
    [Range(0.0f, 0.08f)] public float curvature = 0.025f;
    [Range(0.1f, 1.0f)] public float vignette = 0.35f;
    public float scanlineCount = 360f;
    [Range(0.0f, 0.15f)] public float scanlineIntensity = 0.04f;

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
        crtMaterial.SetFloat("_ScanlineCount", scanlineCount);
        crtMaterial.SetFloat("_ScanlineIntensity", scanlineIntensity);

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