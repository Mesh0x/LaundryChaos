using UnityEngine;

public class BasketLaundryEffect : MonoBehaviour
{
    private Vector3 _startPos;
    private Vector3 _targetPos;
    private float _throwDuration;
    private float _arcHeight;
    private float _timer = 0f;
    private float _rotationSpeed;

    public void SetupEffect(Vector3 start, Vector3 target, float duration, float arc)
    {
        _startPos = start;
        _targetPos = target;
        _throwDuration = duration;
        _arcHeight = arc;
        transform.position = start;

        // Dökülmüş hissi için rastgele dönüş hızı ve başlangıç açısı
        transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        _rotationSpeed = Random.Range(400f, 800f) * (Random.value > 0.5f ? 1f : -1f);
    }

    private void Update()
    {
        _timer += Time.deltaTime;
        float progress = _timer / _throwDuration;

        // Havada fırıl fırıl dönsün dökülürken
        transform.Rotate(Vector3.forward * _rotationSpeed * Time.deltaTime);

        if (progress >= 1f)
        {
            // Süre bitti, makinenin içine girdi ve pıt diye yok oldu!
            Destroy(gameObject);
        }
        else
        {
            // Parabolik süzülme hareketi
            Vector3 currentLinear = Vector3.Lerp(_startPos, _targetPos, progress);
            float height = Mathf.Sin(progress * Mathf.PI) * _arcHeight;
            transform.position = new Vector3(currentLinear.x, currentLinear.y + height, currentLinear.z);
        }
    }
}