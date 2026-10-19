using UnityEngine;

public class CustomCursor : MonoBehaviour
{
    public enum HotspotType
    {
        TopLeft,     // Sol üst uç (0,0)
        Center,      // Tam orta
        Bottom,      // TAM ALTI (Alt-orta uç) - Tıklama noktası görselin en altı olur
        Custom       // Piksel piksel elle girilen nokta
    }

    [Header("Cursor Görseli")]
    [SerializeField] private Texture2D cursorTexture;

    [Header("Tıklama Noktası (Hotspot)")]
    [SerializeField] private HotspotType hotspotType = HotspotType.Bottom;

    [Tooltip("Sadece Custom seçildiğinde kullanılır (Sol üst = 0,0)")]
    [SerializeField] private Vector2 customHotspotPixels = Vector2.zero;

    private void Start()
    {
        SetCustomCursor();
    }

    public void SetCustomCursor()
    {
        if (cursorTexture == null)
        {
            Debug.LogWarning("CustomCursor: 'cursorTexture' atanmamış!");
            return;
        }

        Vector2 hotspot = Vector2.zero;

        switch (hotspotType)
        {
            case HotspotType.TopLeft:
                hotspot = Vector2.zero;
                break;

            case HotspotType.Center:
                hotspot = new Vector2(cursorTexture.width * 0.5f, cursorTexture.height * 0.5f);
                break;

            case HotspotType.Bottom:
                // TAM ALTI: Genişliğin yarısı (X-orta) ve yüksekliğin tamamı (Y-en alt)
                hotspot = new Vector2(cursorTexture.width * 0.5f, cursorTexture.height);
                break;

            case HotspotType.Custom:
                hotspot = customHotspotPixels;
                break;
        }

        // İmleci ve tıklama ucunu sisteme uygula
        Cursor.SetCursor(cursorTexture, hotspot, CursorMode.Auto);
    }

    private void OnDisable()
    {
        // Script kapanırsa veya sahne değişirse orijinal işletim sistemi imlecine geri döner
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
    }
}