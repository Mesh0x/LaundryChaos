using System.Collections;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(BoxCollider2D))]
public class RoomUnlockZone : MonoBehaviour
{
    [Header("Oda Kimliği")]
    [Tooltip("PlayerPrefs için benzersiz oda anahtarı (Örn: Room_Dryer, Room_Ironing)")]
    [SerializeField] private string roomSaveKey = "Room_Dryer_Unlocked";
    [SerializeField] private bool defaultUnlocked = false;

    [Header("Maliyet")]
    [SerializeField] private int cashCost = 5000;
    [SerializeField] private int detergentCost = 0;

    [Header("World-Space Görseller (Canvas Yok)")]
    [Tooltip("Odanın üstünü kaplayan koyu yarı saydam sprite")]
    [SerializeField] private SpriteRenderer roomDarkOverlay;
    [Tooltip("Tıklanacak kilit ikonu veya buton zemin sprite'ı")]
    [SerializeField] private Transform lockVisualRoot;
    [Tooltip("Dünya koordinatındaki TextMeshPro")]
    [SerializeField] private TextMeshPro costText;

    [Header("Açılacak Odanın İçeriği")]
    [Tooltip("Oda açılınca aktif olacak objeler (Makineler, ışıklar, zemin eşyaları)")]
    [SerializeField] private GameObject roomContentRoot;

    [Header("Juice & FX")]
    [SerializeField] private AudioSource unlockSound;
    [SerializeField] private ParticleSystem unlockFX;

    private bool _isUnlocked = false;
    private Vector3 _origLockScale;

    public bool IsUnlocked => _isUnlocked;

    private void Awake()
    {
        if (lockVisualRoot != null)
            _origLockScale = lockVisualRoot.localScale;

        // Kayıt kontrolü
        if (defaultUnlocked)
        {
            _isUnlocked = true;
        }
        else
        {
            _isUnlocked = PlayerPrefs.GetInt(roomSaveKey, 0) == 1;
        }

        ApplyRoomState(instant: true);
    }

    private void Start()
    {
        UpdateCostDisplay();
    }

    // Canvas olmadan 2D Collider üzerinden tıklamayı algılar
    private void OnMouseDown()
    {
        if (_isUnlocked) return;

        TryPurchaseRoom();
    }

    private void TryPurchaseRoom()
    {
        if (GameManager.Instance == null) return;

        // TotalCash -> CurrentCash, TotalDetergent -> CurrentDetergent olarak düzeltildi
        bool hasEnoughCash = GameManager.Instance.CurrentCash >= cashCost;
        bool hasEnoughDetergent = GameManager.Instance.CurrentDetergent >= detergentCost;

        if (hasEnoughCash && hasEnoughDetergent)
        {
            // Parayı kes
            if (cashCost > 0) GameManager.Instance.SpendCash(cashCost);
            if (detergentCost > 0) GameManager.Instance.SpendDetergent(detergentCost);

            // Kaydet
            _isUnlocked = true;
            PlayerPrefs.SetInt(roomSaveKey, 1);
            PlayerPrefs.Save();

            StartCoroutine(UnlockSequenceRoutine());
        }
        else
        {
            // Para yetmedi juice'u
            StartCoroutine(DeniedJuiceRoutine());
        }
    }
    private IEnumerator UnlockSequenceRoutine()
    {
        if (unlockSound != null) unlockSound.Play();
        if (unlockFX != null) unlockFX.Play();

        // Kilit simgesini patlatarak küçült
        if (lockVisualRoot != null)
        {
            float elapsed = 0f;
            float dur = 0.2f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                lockVisualRoot.localScale = Vector3.Lerp(_origLockScale, Vector3.zero, elapsed / dur);
                yield return null;
            }
        }

        ApplyRoomState(instant: false);
    }

    private void ApplyRoomState(bool instant)
    {
        if (_isUnlocked)
        {
            // Kilit açık: Overlay ve kilit butonu yok olur, oda içeriği açılır
            if (GetComponent<Collider2D>() != null) GetComponent<Collider2D>().enabled = false;
            if (lockVisualRoot != null) lockVisualRoot.gameObject.SetActive(false);
            if (costText != null) costText.gameObject.SetActive(false);
            if (roomDarkOverlay != null) roomDarkOverlay.gameObject.SetActive(false);

            if (roomContentRoot != null) roomContentRoot.SetActive(true);
        }
        else
        {
            // Kilit kapalı: Oda karanlık, kilit ve fiyat görünür, içerik pasif
            if (GetComponent<Collider2D>() != null) GetComponent<Collider2D>().enabled = true;
            if (lockVisualRoot != null) lockVisualRoot.gameObject.SetActive(true);
            if (costText != null) costText.gameObject.SetActive(true);
            if (roomDarkOverlay != null) roomDarkOverlay.gameObject.SetActive(true);

            if (roomContentRoot != null) roomContentRoot.SetActive(false);
        }
    }

    private void UpdateCostDisplay()
    {
        if (costText == null) return;

        if (detergentCost > 0 && cashCost > 0)
            costText.text = $"<color=#00E5FF>${cashCost}</color>\n<color=#FFD700>{detergentCost} Det</color>";
        else if (cashCost > 0)
            costText.text = $"<color=#00E5FF>${cashCost}</color>";
        else
            costText.text = $"<color=#FFD700>{detergentCost} Det</color>";
    }

    private IEnumerator DeniedJuiceRoutine()
    {
        if (lockVisualRoot == null) yield break;

        float elapsed = 0f;
        float dur = 0.25f;
        Vector3 origPos = lockVisualRoot.localPosition;

        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float shakeX = Random.Range(-0.08f, 0.08f);
            lockVisualRoot.localPosition = origPos + new Vector3(shakeX, 0f, 0f);
            yield return null;
        }

        lockVisualRoot.localPosition = origPos;
    }
}