using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraAspectKeeper : MonoBehaviour
{
    // Oyununu tasarladığın hedef en-boy oranı (Örn: 16:9 için 16f / 9f = 1.777f)
    [SerializeField] private float targetAspect = 16f / 9f;

    private Camera _cam;
    private float _initialOrthographicSize;

    private void Awake()
    {
        _cam = GetComponent<Camera>();
        _initialOrthographicSize = _cam.orthographicSize;
        AdjustCamera();
    }

    private void Update()
    {
        // Web penceresi anlık boyutlandırılırsa kamerayı uyarla
        AdjustCamera();
    }

    private void AdjustCamera()
    {
        float currentAspect = (float)Screen.width / Screen.height;

        // Ekran daraldığında sahnenin yanları kesilmesin diye kamerayı geriye doğru genişletir
        if (currentAspect < targetAspect)
        {
            _cam.orthographicSize = _initialOrthographicSize * (targetAspect / currentAspect);
        }
        else
        {
            _cam.orthographicSize = _initialOrthographicSize;
        }
    }
}