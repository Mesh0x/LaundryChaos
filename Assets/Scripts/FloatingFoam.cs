using System.Collections;
using UnityEngine;

public class FloatingFoamSprite : MonoBehaviour
{
    private float _speed;
    private float _duration;

    // lifeTime varsayılanı 4.5f yapıldı, speed daha doğal süzülmesi için 0.8f'e dengelendi
    public void Setup(Sprite sprite, Vector2 launchDirection, float speed = 0.8f, float lifeTime = 4.5f, float scale = 1f, string sortingLayer = "Fx", int sortingOrder = 950)
    {
        _speed = speed;
        _duration = lifeTime;

        SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = sortingLayer;
        sr.sortingOrder = sortingOrder;

        StartCoroutine(FoamRoutine(sr, launchDirection, scale));
    }

    private IEnumerator FoamRoutine(SpriteRenderer sr, Vector2 dir, float targetScale)
    {
        float elapsed = 0f;
        transform.localScale = Vector3.zero;
        Vector3 maxScale = Vector3.one * targetScale;

        // Dönüş hızı uzun süreye yayılacağı için daha tatlı ve yavaş dönüyor
        float rotSpeed = Random.Range(-35f, 35f);
        Color baseCol = sr.color;

        while (elapsed < _duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / _duration;

            // Yukarı doğru hafif salınım (zamanla yavaşlayarak havada asılı kalır gibi durur)
            Vector3 move = ((Vector3)dir + Vector3.up * 0.2f) * _speed * (1f - t * 0.5f) * Time.deltaTime;
            transform.position += move;
            transform.Rotate(Vector3.forward * rotSpeed * Time.deltaTime);

            // Büyüyerek doğma (ilk %8'lik dilimde anında görünür hale gelir)
            if (t < 0.08f)
            {
                transform.localScale = Vector3.Lerp(Vector3.zero, maxScale, t / 0.08f);
            }
            // Sönerek kaybolma (ömrünün son %15'ine kadar (%85) tamamen ekranda ve net kalır)
            else if (t > 0.85f)
            {
                float fade = (t - 0.85f) / 0.15f;
                sr.color = new Color(baseCol.r, baseCol.g, baseCol.b, 1f - fade);
                transform.localScale = Vector3.Lerp(maxScale, maxScale * 0.2f, fade);
            }
            else
            {
                // Toplam sürenin %85'lik kısmında tam opak ve tam boyutta kalır
                transform.localScale = maxScale;
                sr.color = baseCol;
            }

            yield return null;
        }

        Destroy(gameObject);
    }
}