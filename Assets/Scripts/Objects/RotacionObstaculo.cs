using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class RotatingObstacle : NetworkBehaviour
{
    public float degreesPerSecond = 90f;
    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
    }

    private void FixedUpdate()
    {
        if (!IsServer) return;
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, degreesPerSecond * Time.fixedDeltaTime, 0f));
    }
}