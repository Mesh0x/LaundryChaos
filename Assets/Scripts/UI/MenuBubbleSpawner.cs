using System.Collections;
using UnityEngine;

public class MenuBubbleSpawner : MonoBehaviour
{
    [Header("Bubble Ayarları")]
    [Tooltip("Uçuşacak kabarcık sprite varyasyonları")]
    [SerializeField] private Sprite[] bubbleSprites;

    [Header("Doğma Alanı (Spawn Box)")]
    [SerializeField] private float minX = -8f;
    [SerializeField] private float maxX = 8f;
    [SerializeField] private float spawnY = -6f;
    [SerializeField] private float destroyY = 7f;

    [Header("Doğma Sıklığı")]
    [SerializeField] private float minSpawnDelay = 0.15f;
    [SerializeField] private float maxSpawnDelay = 0.45f;

    [Header("Hız ve Boyut")]
    [SerializeField] private float minSpeed = 1.2f;
    [SerializeField] private float maxSpeed = 3.0f;
    [SerializeField] private float minScale = 0.5f;
    [SerializeField] private float maxScale = 1.2f;

    [Header("Görünürlük")]
    [SerializeField] private string sortingLayerName = "Fx";
    [SerializeField] private int baseSortingOrder = 500;

    private void Start()
    {
        StartCoroutine(SpawnLoopRoutine());
    }

    private IEnumerator SpawnLoopRoutine()
    {
        while (true)
        {
            SpawnBubble();
            float waitTime = Random.Range(minSpawnDelay, maxSpawnDelay);
            yield return new WaitForSeconds(waitTime);
        }
    }

    private void SpawnBubble()
    {
        if (bubbleSprites == null || bubbleSprites.Length == 0) return;

        Sprite chosenSprite = bubbleSprites[Random.Range(0, bubbleSprites.Length)];
        if (chosenSprite == null) return;

        GameObject bubbleObj = new GameObject("MenuBubble");
        float randomX = Random.Range(minX, maxX);
        bubbleObj.transform.position = new Vector3(randomX, spawnY, 0f);

        float speed = Random.Range(minSpeed, maxSpeed);
        float scale = Random.Range(minScale, maxScale);

        MenuFloatingBubble bubbleComp = bubbleObj.AddComponent<MenuFloatingBubble>();
        bubbleComp.Setup(chosenSprite, speed, scale, destroyY, sortingLayerName, baseSortingOrder);
    }

    private void OnDrawGizmosSelected()
    {
        // Sahne ekranında doğma ve silinme çizgilerini gösterir
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(new Vector3(minX, spawnY, 0f), new Vector3(maxX, spawnY, 0f));
        Gizmos.color = Color.red;
        Gizmos.DrawLine(new Vector3(minX, destroyY, 0f), new Vector3(maxX, destroyY, 0f));
    }
}

public class MenuFloatingBubble : MonoBehaviour
{
    private SpriteRenderer _sr;
    private float _speed;
    private float _destroyY;
    private float _wobbleSpeed;
    private float _wobbleWidth;
    private float _timer;

    public void Setup(Sprite sprite, float speed, float scale, float destroyY, string layerName, int order)
    {
        _sr = gameObject.AddComponent<SpriteRenderer>();
        _sr.sprite = sprite;
        _sr.sortingLayerName = layerName;
        _sr.sortingOrder = order;

        _speed = speed;
        _destroyY = destroyY;
        transform.localScale = Vector3.one * scale;

        _wobbleSpeed = Random.Range(2f, 5f);
        _wobbleWidth = Random.Range(0.2f, 0.6f);
    }

    private void Update()
    {
        _timer += Time.deltaTime;

        // Yukarı hareket + organik sağ-sol salınım
        float horizontalSway = Mathf.Sin(_timer * _wobbleSpeed) * _wobbleWidth * Time.deltaTime;
        transform.position += new Vector3(horizontalSway, _speed * Time.deltaTime, 0f);

        // Ekranın üst sınırını geçince yok ol
        if (transform.position.y >= _destroyY)
        {
            Destroy(gameObject);
        }
    }
}