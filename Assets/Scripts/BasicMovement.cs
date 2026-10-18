using UnityEngine;

public class BasicMovement : MonoBehaviour
{
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float speed = 5f;
    [SerializeField] private float reachDistance = 0.1f;

    private int currentPointIndex = 0;

    void Update()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        Transform targetPoint = waypoints[currentPointIndex];

        // Noktaya doğru ilerle
        transform.position = Vector3.MoveTowards(transform.position, targetPoint.position, speed * Time.deltaTime);

        // Hedefe ulaşıldıysa sıradaki noktaya geç (son noktadan sonra 0'a döner)
        if (Vector3.Distance(transform.position, targetPoint.position) <= reachDistance)
        {
            currentPointIndex = (currentPointIndex + 1) % waypoints.Length;
        }
    }
}