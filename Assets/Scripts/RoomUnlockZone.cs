using System;
using System.Collections;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(BoxCollider2D))]
public class RoomUnlockZone : MonoBehaviour
{
    public static event Action OnAnyRoomUnlocked;

    [Header("Oda Kimliği")]
    [Tooltip("PlayerPrefs için benzersiz oda anahtarı (Örn: Room_Dryer_Unlocked, Room_Iron_Unlocked)")]
    [SerializeField] private string roomSaveKey = "Room_Dryer_Unlocked";
    [SerializeField] private bool defaultUnlocked = false;

    [Header("Maliyet")]
    [SerializeField] private int cashCost = 5000;
    [SerializeField] private int detergentCost = 0;

    [Header("World-Space Görseller (Canvas Yok)")]
    [SerializeField] private SpriteRenderer roomDarkOverlay;
    [SerializeField] private Transform lockVisualRoot;
    [SerializeField] private TextMeshPro costText;

    [Header("Açılacak Odanın İçeriği")]
    [SerializeField] private GameObject roomContentRoot;

    [Header("Juice & FX")]
    [SerializeField] private AudioSource unlockSound;
    [SerializeField] private ParticleSystem unlockFX;

    private bool _isUnlocked = false;
    private bool _initialized = false;
    private Vector3 _origLockScale;

    public bool IsUnlocked
    {
        get
        {
            if (!_initialized) InitializeState();
            return _isUnlocked;
        }
    }

    private void Awake()
    {
        InitializeState();
        ApplyRoomState();
    }

    private void InitializeState()
    {
        if (_initialized) return;
        _initialized = true;

        if (lockVisualRoot != null)
            _origLockScale = lockVisualRoot.localScale;

        if (defaultUnlocked)
        {
            _isUnlocked = true;
        }
        else
        {
            _isUnlocked = PlayerPrefs.GetInt(roomSaveKey, 0) == 1;
        }
    }

    private void Start()
    {
        UpdateCostDisplay();
        OnAnyRoomUnlocked?.Invoke();
    }

    private void OnMouseDown()
    {
        if (IsUnlocked) return;
        TryPurchaseRoom();
    }

    private void TryPurchaseRoom()
    {
        if (GameManager.Instance == null) return;

        bool hasEnoughCash = GameManager.Instance.CurrentCash >= cashCost;
        bool hasEnoughDetergent = GameManager.Instance.CurrentDetergent >= detergentCost;

        if (hasEnoughCash && hasEnoughDetergent)
        {
            if (cashCost > 0) GameManager.Instance.SpendCash(cashCost);
            if (detergentCost > 0) GameManager.Instance.SpendDetergent(detergentCost);

            _isUnlocked = true;
            PlayerPrefs.SetInt(roomSaveKey, 1);
            PlayerPrefs.Save();

            OnAnyRoomUnlocked?.Invoke();
            StartCoroutine(UnlockSequenceRoutine());
        }
        else
        {
            StartCoroutine(DeniedJuiceRoutine());
        }
    }

    private IEnumerator UnlockSequenceRoutine()
    {
        if (unlockSound != null) unlockSound.Play();
        if (unlockFX != null) unlockFX.Play();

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

        ApplyRoomState();
    }

    private void ApplyRoomState()
    {
        if (_isUnlocked)
        {
            if (TryGetComponent<Collider2D>(out var col)) col.enabled = false;
            if (lockVisualRoot != null) lockVisualRoot.gameObject.SetActive(false);
            if (costText != null) costText.gameObject.SetActive(false);
            if (roomDarkOverlay != null) roomDarkOverlay.gameObject.SetActive(false);
            if (roomContentRoot != null) roomContentRoot.SetActive(true);
        }
        else
        {
            if (TryGetComponent<Collider2D>(out var col)) col.enabled = true;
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
            float shakeX = UnityEngine.Random.Range(-0.08f, 0.08f);
            lockVisualRoot.localPosition = origPos + new Vector3(shakeX, 0f, 0f);
            yield return null;
        }

        lockVisualRoot.localPosition = origPos;
    }
}