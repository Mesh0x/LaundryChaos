using UnityEngine;

public class BasicRotate : MonoBehaviour
{
    public float speed = 25f;

    void Start()
    {
        // Oyun başladığında nesneyi Z ekseninde -15 derece döndürür
        transform.Rotate(0f, 0f, -15f);
    }

    void Update()
    {
        // Nesneyi her karede Y ekseni etrafında sürekli döndürür
        // Time.deltaTime, dönüş hızının cihaz performansından bağımsız olmasını sağlar
        transform.Rotate(0f, speed * Time.deltaTime, 0f);
    }
}
