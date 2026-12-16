using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Pon este script en el PREFAB del jugador (el que tiene el NetworkObject).
// Camara en tercera persona que sigue a TU jugador y gira con el raton.
// Esc libera el cursor; clic en el juego para volver a capturarlo.
public class PlayerCamera : NetworkBehaviour
{
    [Header("Posicion")]
    public float followDistance = 5f;
    public float lookHeight = 1f;        // altura del punto al que mira
    public float positionSmooth = 0.08f;

    [Header("Raton")]
    public float sensitivity = 0.12f;
    public float minPitch = -10f;
    public float maxPitch = 60f;

    [Header("Paredes")]
    public float cameraRadius = 0.3f;
    public LayerMask obstacleLayers = ~0;

    // Hacia donde mira la camara (lo usa PlayerController para moverse)
    public float Yaw { get; private set; }

    private Camera cam;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private Vector3 focus;
    private Vector3 focusVelocity;
    private float pitch = 20f;

    public override void OnNetworkSpawn()
    {
        // Los jugadores de otras personas no tocan mi camara
        enabled = IsOwner;
        if (!IsOwner) return;

        Yaw = transform.eulerAngles.y;
        LockCursor(true);

        // Evita que la camara tiemble al seguir un Rigidbody.
        // Solo en el host: en los clientes la posicion llega por la red
        if (IsServer && TryGetComponent(out Rigidbody body))
            body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    public override void OnNetworkDespawn()
    {
        if (!IsOwner) return;

        LockCursor(false);

        // Al desconectar, la camara vuelve a donde estaba (vista del menu)
        if (cam != null)
            cam.transform.SetPositionAndRotation(originalPosition, originalRotation);

        cam = null;
    }

    private void Update()
    {
        if (!IsSpawned || !IsOwner) return;

        var mouse = Mouse.current;
        var kb = Keyboard.current;
        if (mouse == null) return;

        if (kb != null && kb.escapeKey.wasPressedThisFrame) LockCursor(false);

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            // Clic fuera de los botones: volver a capturar el raton
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (mouse.leftButton.wasPressedThisFrame && !overUI) LockCursor(true);
            return;
        }

        Vector2 look = mouse.delta.ReadValue() * sensitivity;
        Yaw = Mathf.Repeat(Yaw + look.x, 360f);
        pitch = Mathf.Clamp(pitch - look.y, minPitch, maxPitch);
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
        }

        focus = Vector3.SmoothDamp(focus, transform.position, ref focusVelocity, positionSmooth);

        Vector3 lookPoint = focus + Vector3.up * lookHeight;
        Quaternion rotation = Quaternion.Euler(pitch, Yaw, 0f);
        Vector3 direction = rotation * Vector3.back;
        float free = followDistance;

        // Si hay una pared en medio, acerca la camara
        foreach (var hit in Physics.SphereCastAll(lookPoint, cameraRadius, direction, followDistance,
                                                  obstacleLayers, QueryTriggerInteraction.Ignore))
        {
            // Ignora jugadores, proyectiles y objetos con fisica
            if (hit.rigidbody != null) continue;
            if (hit.distance > 0f && hit.distance < free) free = hit.distance;
        }

        cam.transform.SetPositionAndRotation(lookPoint + direction * free, rotation);
    }

    private void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}