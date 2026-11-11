using UnityEngine;

public class WorkerYDebugger : MonoBehaviour
{
  /*  private float _lockedY;
    private bool _initialized = false;
    private Vector3 _lastPos;

    private void Start()
    {
        _lockedY = transform.position.y;
        _lastPos = transform.position;
        _initialized = true;
        Debug.Log($"<color=cyan>[DEBUGGER BAŞLADI]:</color> {gameObject.name} başlangıç Y: {_lockedY}");
    }

    private void LateUpdate()
    {
        if (!_initialized) return;

        float currentY = transform.position.y;
        float diff = Mathf.Abs(currentY - _lockedY);

        // Y ekseni 0.05 birimden fazla saparsa anında alarm ver
        if (diff > 0.05f)
        {
            Debug.LogError($"<color=red>🚨 [SAPMA TESPİT EDİLDİ!]:</color> '{gameObject.name}' rotadan çıktı!\n" +
                           $"Beklenen Y: {_lockedY:F2} | Anlık Y: {currentY:F2} | Fark: {diff:F2}\n" +
                           $"Önceki Pozisyon: {_lastPos} -> Şimdiki Pozisyon: {transform.position}");

            // Anında rotaya zorla geri oturt (sorunun geçici çözülüp çözülmediğini görmek için)
            transform.position = new Vector3(transform.position.x, _lockedY, transform.position.z);
        }

        _lastPos = transform.position;
    }*/
}