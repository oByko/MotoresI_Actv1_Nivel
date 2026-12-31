using UnityEngine;

[DefaultExecutionOrder(-10)]
public class MovingPlatform : MonoBehaviour
{
    public Vector3 DeltaPosition { get; private set; }
    private Vector3 lastPosition;

    private void Start()
    {
        lastPosition = transform.position;
    }

    private void FixedUpdate()
    {
        DeltaPosition = transform.position - lastPosition;
        lastPosition = transform.position;
    }
}