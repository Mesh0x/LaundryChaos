using UnityEngine;

/// <summary>
/// Procedural duman/buhar partikülleri için TEK ortak materyal ve texture.
/// Eskiden her makine kendi 32x32 texture + materyalini üretiyordu.
/// </summary>
public static class SharedParticleMaterial
{
    private static Material _material;
    private static Texture2D _texture;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _material = null;
        _texture = null;
    }

    public static Material Get()
    {
        if (_material != null) return _material;

        const int res = 32;
        _texture = new Texture2D(res, res, TextureFormat.RGBA32, false);
        _texture.filterMode = FilterMode.Bilinear;
        _texture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[res * res];
        Vector2 center = new Vector2((res - 1) * 0.5f, (res - 1) * 0.5f);
        float maxDist = (res - 1) * 0.5f;

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                float alpha = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(dist / maxDist));
                pixels[y * res + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        _texture.SetPixels(pixels);
        _texture.Apply();

        Shader shader = Shader.Find("Sprites/Default");
        _material = new Material(shader);
        _material.mainTexture = _texture;
        return _material;
    }
}