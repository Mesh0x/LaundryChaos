using System.Collections;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

[RequireComponent(typeof(Collider2D))]
public class LaundryCat : MonoBehaviour
{
    [Header("Görsel Referans")]
    [SerializeField] private SpriteRenderer catRenderer;

    [Header("Idle (Boşta Duruş) Animasyonu")]
    [SerializeField] private Sprite[] idleSprites;
    [SerializeField] private float idleAnimationFps = 4f;

    [Header("Sevilme Animasyonu")]
    [SerializeField] private Sprite[] petAnimationSprites;
    [SerializeField] private float petAnimationFps = 6f;
    [SerializeField] private int petLoopCount = 2;

    [Header("Kalp Efekti")]
    [SerializeField] private Sprite heartSprite;
    [SerializeField] private int minHeartCount = 3;
    [SerializeField] private int maxHeartCount = 6;
    [SerializeField] private string sortingLayerName = "Fx";
    [SerializeField] private int baseSortingOrder = 950;

    [Header("Uçan Para Efekti")]
    [SerializeField] private Sprite cashSprite;
    [SerializeField] private int minCoinBurstCount = 3;
    [SerializeField] private int maxCoinBurstCount = 6;

    [Header("Gövde Esneme / Zıplama")]
    [SerializeField] private float squashX = 1.15f;
    [SerializeField] private float squashY = 0.85f;
    [SerializeField] private float bounceDuration = 0.2f;

    private Vector3 _originalScale;
    private Coroutine _idleRoutine;
    private Coroutine _petRoutine;
    private Coroutine _bounceRoutine;
    private bool _isBeingPet = false;

    private void Start()
    {
        if (catRenderer == null)
            catRenderer = GetComponent<SpriteRenderer>();

        _originalScale = transform.localScale;
        StartIdleLoop();
    }

    private void OnMouseDown()
    {
        PetCat();
    }

    public void PetCat()
    {
        if (_bounceRoutine != null) StopCoroutine(_bounceRoutine);
        _bounceRoutine = StartCoroutine(BounceRoutine());

        SpawnHearts();

        if (CatTipJar.Instance != null)
        {
            int totalTip = CatTipJar.Instance.ClaimStoredTip();

            if (totalTip > 0)
            {
                StartCoroutine(SpawnCashBurstRoutine(totalTip));
            }
            else
            {
                SpawnFloatingHeartText("<color=#FF88AA><3</color>");
            }
        }

        if (_petRoutine != null) StopCoroutine(_petRoutine);
        _petRoutine = StartCoroutine(PetAnimationRoutine());
    }

    private IEnumerator SpawnCashBurstRoutine(int totalCash)
    {
        if (SoundManager.Instance != null) SoundManager.Instance.PlayCashSound();

        // Sprite atanmadıysa para havada kaybolmasın, direkt ekle
        if (cashSprite == null)
        {
            if (GameManager.Instance != null) GameManager.Instance.AddCashOnly(totalCash);
            yield break;
        }

        int coinCount = Random.Range(minCoinBurstCount, maxCoinBurstCount + 1);
        int basePerCoin = totalCash / coinCount;
        int remainder = totalCash % coinCount;

        for (int i = 0; i < coinCount; i++)
        {
            GameObject cashObj = new GameObject("CatFloatingCashSprite");

            float offsetX = Random.Range(-0.35f, 0.35f);
            float offsetY = Random.Range(0.2f, 0.6f);
            cashObj.transform.position = transform.position + new Vector3(offsetX, offsetY, 0f);

            Vector2 launchDir = new Vector2(Random.Range(-0.85f, 0.85f), Random.Range(0.7f, 1.4f)).normalized;
            float randomScale = Random.Range(0.85f, 1.15f);
            int order = baseSortingOrder + 100 + i;

            int coinReward = basePerCoin + (i == coinCount - 1 ? remainder : 0);

            FloatingCashSprite floatingFx = cashObj.AddComponent<FloatingCashSprite>();
            floatingFx.Setup(cashSprite, launchDir, coinReward, randomScale, sortingLayerName, order);

            yield return new WaitForSeconds(0.025f);
        }
    }

    private void SpawnFloatingHeartText(string text)
    {
        GameObject textObj = new GameObject("CatHeartText");
        textObj.transform.position = transform.position + new Vector3(0f, 0.6f, 0f);

        TextMeshPro tmp = textObj.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = 5f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.sortingLayerID = SortingLayer.NameToID(sortingLayerName);
        tmp.sortingOrder = baseSortingOrder + 50;

        StartCoroutine(FloatingTextRoutine(textObj, tmp));
    }

    private IEnumerator FloatingTextRoutine(GameObject textObj, TextMeshPro tmp)
    {
        float elapsed = 0f;
        float duration = 0.8f;
        Vector3 startPos = textObj.transform.position;
        Vector3 endPos = startPos + new Vector3(0f, 0.6f, 0f);
        Color startColor = tmp.color;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            textObj.transform.position = Vector3.Lerp(startPos, endPos, t);
            tmp.color = new Color(startColor.r, startColor.g, startColor.b, Mathf.Lerp(1f, 0f, t));
            yield return null;
        }

        Destroy(textObj);
    }

    private void StartIdleLoop()
    {
        if (_idleRoutine != null) StopCoroutine(_idleRoutine);
        _idleRoutine = StartCoroutine(IdleAnimationRoutine());
    }

    private IEnumerator IdleAnimationRoutine()
    {
        if (catRenderer == null || idleSprites == null || idleSprites.Length == 0) yield break;

        int frameIndex = 0;
        float frameDuration = idleAnimationFps > 0f ? (1f / idleAnimationFps) : 0.25f;

        while (true)
        {
            if (!_isBeingPet)
            {
                if (idleSprites[frameIndex] != null)
                {
                    catRenderer.sprite = idleSprites[frameIndex];
                }

                frameIndex = (frameIndex + 1) % idleSprites.Length;
            }

            yield return new WaitForSeconds(frameDuration);
        }
    }

    private IEnumerator PetAnimationRoutine()
    {
        _isBeingPet = true;

        if (catRenderer != null && petAnimationSprites != null && petAnimationSprites.Length > 0)
        {
            float frameDuration = petAnimationFps > 0f ? (1f / petAnimationFps) : 0.15f;

            for (int loop = 0; loop < petLoopCount; loop++)
            {
                for (int i = 0; i < petAnimationSprites.Length; i++)
                {
                    if (petAnimationSprites[i] != null)
                    {
                        catRenderer.sprite = petAnimationSprites[i];
                    }

                    yield return new WaitForSeconds(frameDuration);
                }
            }
        }
        else
        {
            yield return new WaitForSeconds(bounceDuration);
        }

        _isBeingPet = false;
        _petRoutine = null;
    }

    private void SpawnHearts()
    {
        if (heartSprite == null) return;

        int count = Random.Range(minHeartCount, maxHeartCount + 1);

        for (int i = 0; i < count; i++)
        {
            GameObject heartObj = new GameObject("CatHeartParticle");
            heartObj.transform.position = transform.position + new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0.2f, 0.5f), 0f);

            Vector2 floatDir = new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(0.8f, 1.4f)).normalized;
            float heartScale = Random.Range(0.7f, 1.1f);
            float floatSpeed = Random.Range(1.2f, 2.0f);
            float lifeTime = Random.Range(1.0f, 1.5f);

            FloatingCatHeart heartComp = heartObj.AddComponent<FloatingCatHeart>();
            heartComp.Setup(heartSprite, floatDir, floatSpeed, lifeTime, heartScale, sortingLayerName, baseSortingOrder + i);
        }
    }

    private IEnumerator BounceRoutine()
    {
        float halfDuration = bounceDuration * 0.4f;
        float returnDuration = bounceDuration * 0.6f;

        Vector3 targetSquash = new Vector3(_originalScale.x * squashX, _originalScale.y * squashY, _originalScale.z);
        float elapsed = 0f;

        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            transform.localScale = Vector3.Lerp(_originalScale, targetSquash, elapsed / halfDuration);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < returnDuration)
        {
            elapsed += Time.deltaTime;
            transform.localScale = Vector3.Lerp(targetSquash, _originalScale, Mathf.SmoothStep(0f, 1f, elapsed / returnDuration));
            yield return null;
        }

        transform.localScale = _originalScale;
        _bounceRoutine = null;
    }
}