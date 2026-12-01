using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Bumper : NetworkBehaviour
{
    public float force = 12f;

    private void Awake()
    {
        GetComponent<Rigidbody>().isKinematic = true;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!IsServer) return;

        var player = collision.collider.GetComponentInParent<PlayerController>();
        if (player == null) return;

       
        Vector3 dir = player.transform.position - transform.position;
        player.ApplyKnockback(dir, force);
    }
}