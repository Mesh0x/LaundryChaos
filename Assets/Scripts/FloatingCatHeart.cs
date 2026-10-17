using UnityEngine;

public class FloatingCatHeart : MonoBehaviour
{
    private SpriteRenderer _sr;
    private Vector2 _moveDir;
    private float _speed;
    private float _lifeTime;
    private float _timer;
    private Color _baseColor;
    private float _wobbleSpeed;
    private float _wobbleWidth;

    public void Setup(Sprite sprite, Vector2 dir, float speed, float lifeTime, float scale, string layerName, int order)
    {
        _sr = gameObject.AddComponent<SpriteRenderer>();
        _sr.sprite = sprite;
        _sr.sortingLayerName = layerName;
        _sr.sortingOrder = order;

        // Rengi net, parlak ve tam opak olarak zorla
        _baseColor = Color.white; 
        _sr.color = _baseColor;

        _moveDir = dir;
        _speed = speed;
        _lifeTime = lifeTime;

        transform.localScale = Vector3.one * scale;
        _wobbleSpeed = Random.Range(4f, 8f);
        _wobbleWidth = Random.Range(0.2f, 0.5f);
    }

    private void Update()
    {
        _timer += Time.deltaTime;

        // Yukarı doğru hareket ve sağa-sola tatlı salınım
        float horizontalSway = Mathf.Sin(_timer * _wobbleSpeed) * _wobbleWidth * Time.deltaTime;
        transform.position += (Vector3)(_moveDir * _speed * Time.deltaTime) + new Vector3(horizontalSway, 0f, 0f);

        // Ömrünün ilk %60'ında net ve tam parlak kalsın, sadece son %40'ında solsun
        float progress = _timer / _lifeTime;
        float alpha = 1f;

        if (progress > 0.6f)
        {
            // 0.6 ile 1.0 arasında 1'den 0'a doğru yumuşakça söner
            alpha = Mathf.InverseLerp(1f, 0.6f, progress);
        }

        if (_sr != null)
        {
            _sr.color = new Color(_baseColor.r, _baseColor.g, _baseColor.b, alpha);
        }

        if (_timer >= _lifeTime)
        {
            Destroy(gameObject);
        }
    }
}