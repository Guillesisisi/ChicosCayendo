using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Projectile : NetworkBehaviour
{
    public float speed = 15f;
    public float lifetime = 5f;

    private Rigidbody rb;
    private ulong shooterId;
    private bool consumed;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    
    public void Init(ulong shooter)
    {
        shooterId = shooter;
    }

    public override void OnNetworkSpawn()
    {
        rb.useGravity = false;
        rb.isKinematic = !IsServer;

        if (IsServer)
        {
            rb.linearVelocity = transform.forward * speed;
            Invoke(nameof(DespawnSelf), lifetime);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer || consumed) return;

        var player = other.GetComponentInParent<PlayerController>();
        if (player != null)
        {
            if (player.OwnerClientId == shooterId) return; 

            player.ServerRandomizeColor();
            DespawnSelf();
            return;
        }

        
        if (!other.isTrigger)
            DespawnSelf();
    }

    private void DespawnSelf()
    {
        if (consumed) return;
        consumed = true;

        if (NetworkObject.IsSpawned)
            NetworkObject.Despawn();
    }
}