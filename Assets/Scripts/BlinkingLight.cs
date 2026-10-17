using UnityEngine;
using System.Collections;
using UnityEngine.Rendering.Universal;

public class BlinkingLight : MonoBehaviour
{
    [SerializeField] private Light2D targetLight;
    [SerializeField] private float minDelay = 0.1f;
    [SerializeField] private float maxDelay = 0.5f;

    private void Start()
    {
        StartCoroutine(Blink());
    }

    private IEnumerator Blink()
    {
        while (true)
        {
            targetLight.enabled = !targetLight.enabled;

            float delay = Random.Range(minDelay, maxDelay);
            yield return new WaitForSeconds(delay);
        }
    }
}