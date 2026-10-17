using UnityEngine;

[DefaultExecutionOrder(1000)]
public class PatrolWorkerShadow1 : MonoBehaviour
{
    [Header("Referanslar")]
    [SerializeField] private SpriteRenderer sourceRenderer;
    [SerializeField] private SpriteRenderer shadowRenderer;

    [Header("Gölge Görünümü")]
    [SerializeField] private Color shadowColor = new Color(0.04f, 0.03f, 0.03f, 0.42f);
    [SerializeField] private Vector3 shadowOffset = new Vector3(0.08f, -0.2f, 0f);
    [SerializeField] private Vector3 shadowScale = new Vector3(1f, 0.35f, 1f);

    private void Awake()
    {
        if (sourceRenderer == null)
            sourceRenderer = GetComponent<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        if (sourceRenderer == null || shadowRenderer == null)
            return;

        // PatrolWorker'ın o anda gösterdiği animasyon karesini ve yönünü kopyala.
        shadowRenderer.sprite = sourceRenderer.sprite;
        shadowRenderer.flipX = sourceRenderer.flipX;
        shadowRenderer.flipY = sourceRenderer.flipY;

        shadowRenderer.color = shadowColor;
        shadowRenderer.sortingLayerID = sourceRenderer.sortingLayerID;
        shadowRenderer.sortingOrder = sourceRenderer.sortingOrder - 1;
        shadowRenderer.enabled = sourceRenderer.enabled && sourceRenderer.sprite != null;

        // Gölge, karakter hareket ederken onunla birlikte taşınır.
        Transform shadowTransform = shadowRenderer.transform;
        shadowTransform.localPosition = shadowOffset;
        shadowTransform.localRotation = Quaternion.identity;
        shadowTransform.localScale = shadowScale;
    }
}