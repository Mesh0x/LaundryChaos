using UnityEngine;

public class EnvironmentVisibilityController : MonoBehaviour
{
    public static EnvironmentVisibilityController Instance { get; private set; }

    [Header("Ebeveyn Obje")]
    [Tooltip("Kapanacak olan tüm makinelerin, işçilerin ve zeminin bağlı olduğu ana obje")]
    [SerializeField] private GameObject environmentRoot;

    private bool _isEnvironmentVisible = true;
    public bool IsEnvironmentVisible => _isEnvironmentVisible;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    /// <summary>
    /// false verilirse oyun arkada akar ama çizimler ve tıklamalar gizlenir.
    /// true verilirse hem root hem de dışarıda oluşmuş çamaşırlar görünür yapılır.
    /// </summary>
    public void SetEnvironmentVisible(bool isVisible)
{
    _isEnvironmentVisible = isVisible;

    if (environmentRoot != null)
    {
        Renderer[] allRenderers = environmentRoot.GetComponentsInChildren<Renderer>(true);
        Debug.Log($"[EnvVisibility] isVisible={isVisible} -> {allRenderers.Length} renderer etkileniyor içinde: {environmentRoot.name}");
        for (int i = 0; i < allRenderers.Length; i++)
        {
            if (allRenderers[i] != null)
            {
                allRenderers[i].enabled = isVisible;
            }
        }
    }

        // 2. environmentRoot altında OLMAYAN tüm LaundryBomb / Çamaşır objelerini de güncelle
        LaundryBomb[] allBombs = FindObjectsByType<LaundryBomb>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allBombs.Length; i++)
        {
            if (allBombs[i] != null)
            {
                if (allBombs[i].TryGetComponent<Renderer>(out Renderer r))
                {
                    r.enabled = isVisible;
                }

                // Panel açıkken yerdeki çamaşırlara yanlışlıkla tıklanmasını engelle
                if (allBombs[i].TryGetComponent<Collider2D>(out Collider2D col))
                {
                    col.enabled = isVisible;
                }
            }
        }
    }

    // Ağaç açıkken havaya yeni fırlatılan çamaşırları gizler
    public void HideNewObjectRenderer(GameObject target)
    {
        if (_isEnvironmentVisible || target == null) return;

        if (target.TryGetComponent<Renderer>(out Renderer rend))
        {
            rend.enabled = false;
        }

        // Panel açıkken tıklanamasın
        if (target.TryGetComponent<Collider2D>(out Collider2D col))
        {
            col.enabled = false;
        }
    }
}