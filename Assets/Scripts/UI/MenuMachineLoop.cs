using System.Collections;
using UnityEngine;

public class MenuMachineLoop : MonoBehaviour
{
    [Header("Referanslar")]
    [SerializeField] private SpriteRenderer machineRenderer;

    [Header("Animasyon Kareleri")]
    [Tooltip("Yıkama esnasında dönecek sprite kareleri")]
    [SerializeField] private Sprite[] washingSprites;
    [SerializeField] private float animationFps = 8f;

    private Coroutine _loopRoutine;

    private void Start()
    {
        if (machineRenderer == null)
            machineRenderer = GetComponent<SpriteRenderer>();

        if (washingSprites != null && washingSprites.Length > 0)
        {
            _loopRoutine = StartCoroutine(AnimateRoutine());
        }
    }

    private IEnumerator AnimateRoutine()
    {
        int index = 0;
        float delay = animationFps > 0f ? (1f / animationFps) : 0.12f;

        while (true)
        {
            if (washingSprites[index] != null && machineRenderer != null)
            {
                machineRenderer.sprite = washingSprites[index];
            }

            index = (index + 1) % washingSprites.Length;
            yield return new WaitForSeconds(delay);
        }
    }

    private void OnDisable()
    {
        if (_loopRoutine != null)
        {
            StopCoroutine(_loopRoutine);
            _loopRoutine = null;
        }
    }
}