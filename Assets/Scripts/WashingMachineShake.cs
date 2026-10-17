using UnityEngine;

public class WashingMachineShake : MonoBehaviour
{
    [Header("Titreşim")]
    [SerializeField] private float intensity = 0.02f;
    [SerializeField] private float speed = 40f;

    private Vector3 startLocalPos;

    void Awake()
    {
        startLocalPos = transform.localPosition;
    }

    void Update()
    {
        float x = Mathf.PerlinNoise(Time.time * speed, 0f) - 0.5f;
        float y = Mathf.PerlinNoise(0f, Time.time * speed) - 0.5f;

        transform.localPosition = startLocalPos + new Vector3(x, y, 0f) * intensity;
    }

    private void OnDisable()
    {
        transform.localPosition = startLocalPos;
    }
}