 using UnityEngine;
using UnityEngine.EventSystems; // UI kontrolü için eklendi

[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    [Header("Zoom Ayarları (Orthographic)")]
    [SerializeField] private float minZoom = 3.5f;
    [SerializeField] private float maxZoom = 14.0f;
    [SerializeField] private float zoomSensitivity = 3.0f;
    [SerializeField] private float zoomDampening = 12f;

    [Header("Kaydırma (Pan) Ayarları")]
    [SerializeField] private float panDampening = 15f;

    [Header("Bina Sınırları (World Coordinates)")]
    [SerializeField] private bool useBounds = true;
    [SerializeField] private Vector2 mapMinBounds = new Vector2(-20f, -15f);
    [SerializeField] private Vector2 mapMaxBounds = new Vector2(30f, 15f);

    private Camera _cam;
    private float _targetZoom;
    private Vector3 _targetPosition;
    private Vector3 _lastWorldPos;
    private bool _isDragging = false;

    private void Awake()
    {
        _cam = GetComponent<Camera>();
        _cam.orthographic = true;
        _targetZoom = _cam.orthographicSize;
        _targetPosition = transform.position;
    }

    private void Update()
    {
        HandleZoom();
        HandlePan();
        SmoothMoveAndClamp();
    }

    /// <summary>
    /// İmlecin herhangi bir UI elemanı (Panel, Buton vb.) üzerinde olup olmadığını kontrol eder.
    /// </summary>
    private bool IsPointerOverUI()
    {
        if (EventSystem.current == null) return false;

#if ENABLE_INPUT_SYSTEM
        // Yeni Input System için dokunma / fare pointer id'si
        return EventSystem.current.IsPointerOverGameObject();
#else
        return EventSystem.current.IsPointerOverGameObject();
#endif
    }

    private Vector2 GetCurrentMouseScreenPos()
    {
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Mouse.current != null)
            return UnityEngine.InputSystem.Mouse.current.position.ReadValue();
        return Vector2.zero;
#else
        return Input.mousePosition;
#endif
    }

    private void HandleZoom()
    {
        // İmleç UI üzerindeyse zoom yapılmasını engelle
        if (IsPointerOverUI()) return;

        float scroll = 0f;

#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Mouse.current != null)
        {
            scroll = UnityEngine.InputSystem.Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
                scroll = Mathf.Sign(scroll);
        }
#else
        scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.01f)
            scroll = Mathf.Sign(scroll);
#endif

        if (Mathf.Abs(scroll) > 0.01f)
        {
            _targetZoom -= scroll * zoomSensitivity;
            _targetZoom = Mathf.Clamp(_targetZoom, minZoom, maxZoom);
        }
    }

    private void HandlePan()
    {
        bool isMouseDown = false;
        bool isMouseHeld = false;
        bool isMouseUp = false;

#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Mouse.current != null)
        {
            var middleBtn = UnityEngine.InputSystem.Mouse.current.middleButton;
            isMouseDown = middleBtn.wasPressedThisFrame;
            isMouseHeld = middleBtn.isPressed;
            isMouseUp = middleBtn.wasReleasedThisFrame;
        }
#else
        isMouseDown = Input.GetMouseButtonDown(2);
        isMouseHeld = Input.GetMouseButton(2);
        isMouseUp = Input.GetMouseButtonUp(2);
#endif

        Vector2 mousePos = GetCurrentMouseScreenPos();
        Vector3 screenPoint = new Vector3(mousePos.x, mousePos.y, -transform.position.z);

        // Tıklama başladığında imleç UI üzerindeyse sürüklemeyi başlatma
        if (isMouseDown)
        {
            if (!IsPointerOverUI())
            {
                _lastWorldPos = _cam.ScreenToWorldPoint(screenPoint);
                _isDragging = true;
            }
        }

        if (isMouseHeld && _isDragging)
        {
            Vector3 currentWorldPos = _cam.ScreenToWorldPoint(screenPoint);
            Vector3 delta = _lastWorldPos - currentWorldPos;

            _targetPosition.x += delta.x;
            _targetPosition.y += delta.y;

            _lastWorldPos = _cam.ScreenToWorldPoint(screenPoint);
        }

        if (isMouseUp)
        {
            _isDragging = false;
        }
    }

    private void SmoothMoveAndClamp()
    {
        _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, _targetZoom, Time.deltaTime * zoomDampening);

        if (useBounds)
        {
            float vertExtent = _cam.orthographicSize;
            float horzExtent = vertExtent * Screen.width / Screen.height;

            float minX = mapMinBounds.x + horzExtent;
            float maxX = mapMaxBounds.x - horzExtent;
            float minY = mapMinBounds.y + vertExtent;
            float maxY = mapMaxBounds.y - vertExtent;

            if (minX > maxX) _targetPosition.x = (mapMinBounds.x + mapMaxBounds.x) * 0.5f;
            else _targetPosition.x = Mathf.Clamp(_targetPosition.x, minX, maxX);

            if (minY > maxY) _targetPosition.y = (mapMinBounds.y + mapMaxBounds.y) * 0.5f;
            else _targetPosition.y = Mathf.Clamp(_targetPosition.y, minY, maxY);
        }

        transform.position = Vector3.Lerp(
            transform.position,
            new Vector3(_targetPosition.x, _targetPosition.y, transform.position.z),
            Time.deltaTime * panDampening
        );
    }

    private void OnDrawGizmos()
    {
        if (!useBounds) return;
        Gizmos.color = Color.red;
        Vector3 center = (mapMinBounds + mapMaxBounds) * 0.5f;
        Vector3 size = mapMaxBounds - mapMinBounds;
        Gizmos.DrawWireCube(center, size);
    }
}