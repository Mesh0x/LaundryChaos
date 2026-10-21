using UnityEngine;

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
    private Vector3 _dragOrigin;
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

    private void HandleZoom()
    {
        // 1. Hem Eski hem Yeni Input sistemini destekleyen Scroll okuması
        float scroll = 0f;

#if ENABLE_INPUT_SYSTEM
        // Yeni Input System kullanılıyorsa
        if (UnityEngine.InputSystem.Mouse.current != null)
        {
            scroll = UnityEngine.InputSystem.Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                scroll = Mathf.Sign(scroll); // Normalize et (+1 veya -1)
            }
        }
#else
        // Eski Standart Input Manager
        scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.01f)
        {
            scroll = Mathf.Sign(scroll);
        }
#endif

        // Scroll algılandıysa boyutu güncelle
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

        if (isMouseDown)
        {
            _dragOrigin = _cam.ScreenToWorldPoint(Input.mousePosition);
            _isDragging = true;
        }

        if (isMouseHeld && _isDragging)
        {
            Vector3 currentPos = _cam.ScreenToWorldPoint(Input.mousePosition);
            Vector3 diff = _dragOrigin - currentPos;
            _targetPosition += diff;
        }

        if (isMouseUp)
        {
            _isDragging = false;
        }
    }

    private void SmoothMoveAndClamp()
    {
        // Zoom geçişi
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