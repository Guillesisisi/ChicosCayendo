using Unity.Netcode;
using UnityEngine;

public class DebugRed : NetworkBehaviour
{
    void OnGUI()
    {
        if (!IsSpawned) return;

        float y = 20 + OwnerClientId * 25;
        GUI.Label(new Rect(10, y, 600, 25),
            $"Jugador {OwnerClientId}  mio={IsOwner}  pos={transform.position}");
    }
}