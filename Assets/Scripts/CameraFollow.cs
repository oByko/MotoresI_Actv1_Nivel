using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Objetivo")]
    [SerializeField] private Transform target;

    [Header("Encuadre respecto al jugador")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 12f, -10f);

    [Header("Suavizado")]
    [SerializeField] private float smoothTime = 0.15f;
    [SerializeField] private bool followY = true;

    private Vector3 currentVelocity = Vector3.zero;
    private float fixedY;

    void Start()
    {
        if (target != null)
        {
            fixedY = target.position.y + offset.y;
            SnapToTarget();
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        float targetY = followY ? (target.position.y + offset.y) : fixedY;
        Vector3 desiredPosition = new Vector3(
            target.position.x + offset.x,
            targetY,
            target.position.z + offset.z
        );

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref currentVelocity,
            smoothTime
        );
    }

    public void SnapToTarget()
    {
        if (target == null) return;

        float targetY = followY ? (target.position.y + offset.y) : fixedY;
        transform.position = new Vector3(
            target.position.x + offset.x,
            targetY,
            target.position.z + offset.z
        );
        currentVelocity = Vector3.zero;
    }
}
