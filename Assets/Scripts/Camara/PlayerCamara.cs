using Unity.Netcode;
using UnityEngine;

// Pon este script en el PREFAB del jugador (el que tiene el NetworkObject).
// Camara en tercera persona que sigue con suavidad a TU jugador.
public class PlayerCamera : NetworkBehaviour
{
    [Header("Posicion")]
    public float followDistance = 5f;    // cuanto queda por detras
    public float followHeight = 3f;      // altura de la camara
    public float lookHeight = 1f;        // altura del punto al que mira

    [Header("Suavizado (mas alto = mas lento)")]
    public float positionSmooth = 0.1f;
    public float turnSmooth = 0.25f;

    [Header("Paredes")]
    public float cameraRadius = 0.3f;
    public LayerMask obstacleLayers = ~0;

    private Camera cam;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private Vector3 focus;
    private Vector3 focusVelocity;
    private float yaw;
    private float yawVelocity;

    public override void OnNetworkSpawn()
    {
        // Los jugadores de otras personas no tocan mi camara
        enabled = IsOwner;

        // Evita que la camara tiemble al seguir un Rigidbody.
        // Solo en el host: en los clientes la posicion llega por la red
        if (IsOwner && IsServer && TryGetComponent(out Rigidbody body))
            body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    public override void OnNetworkDespawn()
    {
        // Al desconectar, la camara vuelve a donde estaba (vista del menu)
        if (IsOwner && cam != null)
            cam.transform.SetPositionAndRotation(originalPosition, originalRotation);

        cam = null;
    }

    private void LateUpdate()
    {
        if (!IsSpawned || !IsOwner) return;

        // Se busca aqui para que siga funcionando si cambias de escena
        if (cam == null)
        {
            cam = Camera.main;
            if (cam == null) return;
            originalPosition = cam.transform.position;
            originalRotation = cam.transform.rotation;
            focus = transform.position;
            yaw = transform.eulerAngles.y;
        }

        focus = Vector3.SmoothDamp(focus, transform.position, ref focusVelocity, positionSmooth);
        yaw = Mathf.SmoothDampAngle(yaw, transform.eulerAngles.y, ref yawVelocity, turnSmooth);

        Vector3 lookPoint = focus + Vector3.up * lookHeight;
        Vector3 offset = Quaternion.Euler(0f, yaw, 0f)
                       * new Vector3(0f, followHeight - lookHeight, -followDistance);

        // Si hay una pared en medio, acerca la camara
        float length = offset.magnitude;
        Vector3 direction = offset / length;
        float free = length;

        foreach (var hit in Physics.SphereCastAll(lookPoint, cameraRadius, direction, length,
                                                  obstacleLayers, QueryTriggerInteraction.Ignore))
        {
            // Ignora jugadores, proyectiles y objetos con fisica
            if (hit.rigidbody != null) continue;
            if (hit.distance > 0f && hit.distance < free) free = hit.distance;
        }

        cam.transform.position = lookPoint + direction * free;
        cam.transform.rotation = Quaternion.LookRotation(-direction);
    }
}