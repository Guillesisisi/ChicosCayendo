using Unity.Netcode;
using UnityEngine;

public class Lava : NetworkBehaviour
{
    [SerializeField] private Transform StartPoint;
    [SerializeField] private float LavaVelocity;

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;

        transform.position = StartPoint.position;
    }

    private void FixedUpdate()
    {
        if (!IsServer) return;

        rb.linearVelocity = Vector3.up * LavaVelocity;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer) return;

        if (other.CompareTag("Player"))
        {
            // Gestionar jugador
        }
    }
}