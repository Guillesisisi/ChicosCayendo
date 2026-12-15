using DG.Tweening;
using Unity.Netcode;
using UnityEngine;

public class Checkpoint : NetworkBehaviour
{
    [SerializeField] private Lava lava;
    private void OnTriggerEnter(Collider other)
    {

        if (!IsServer) return;

        lava.RemoveCheckpoint(this.gameObject);

    }

}
