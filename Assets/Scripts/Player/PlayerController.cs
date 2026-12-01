using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(AudioSource))]
public class PlayerController : NetworkBehaviour
{
    public float speed = 5f;
    public float jumpForce = 6f;
    public float groundCheckDistance = 0.1f;
    public float rotationSpeed = 720f;
    public AudioClip jumpSound;
    public LayerMask groundMask = ~0;

    [Header("Disparo")]
    public GameObject projectilePrefab;
    public float fireCooldown = 0.4f;
    public float spawnOffset = 1f;

    [Header("Knockback")]
    public float knockbackDecay = 20f;

    [Header("Coger y lanzar")]
    public float grabRange = 2f;
    public float throwForce = 10f;
    public float throwUpward = 0.3f;

    private Rigidbody rb;
    private CapsuleCollider col;
    private AudioSource audioSource;
    private Renderer rend;
    private Vector2 serverInput;
    private Vector2 lastSentInput;
    private Vector3 knockback;          // solo servidor
    private float nextFireTime;         // solo servidor
    private NetworkGrabbable held;      // solo servidor

    private NetworkVariable<Color> playerColor = new NetworkVariable<Color>(Color.white);
    private NetworkVariable<FixedString32Bytes> playerName = new NetworkVariable<FixedString32Bytes>();

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<CapsuleCollider>();
        audioSource = GetComponent<AudioSource>();
        rend = GetComponent<Renderer>();
    }

    public override void OnNetworkSpawn()
    {
        rb.isKinematic = !IsServer;

        playerColor.OnValueChanged += OnColorChanged;
        playerName.OnValueChanged += OnNameChanged;

        if (IsServer)
        {
            playerName.Value = "Jugador " + OwnerClientId;
            playerColor.Value = RandomColor();
            ApplyColor(playerColor.Value);
            Debug.Log($"Nombre de jugador establecido: {playerName.Value}");
        }
        else
        {
            ApplyColor(playerColor.Value);
            Debug.Log($"Nombre de jugador: {playerName.Value}");
        }
    }

    public override void OnNetworkDespawn()
    {
        playerColor.OnValueChanged -= OnColorChanged;
        playerName.OnValueChanged -= OnNameChanged;
        serverInput = Vector2.zero;
        knockback = Vector3.zero;

        // Si se va con un objeto en las manos, lo soltamos
        if (IsServer && held != null)
        {
            held.ServerRelease(Vector3.zero);
            held = null;
        }
    }

    private void OnColorChanged(Color previous, Color current) => ApplyColor(current);

    private void OnNameChanged(FixedString32Bytes previous, FixedString32Bytes current)
    {
        Debug.Log($"Nombre de jugador establecido: {current} (antes: {previous})");
    }

    private void ApplyColor(Color c)
    {
        if (rend != null)
            rend.material.color = c;
    }

    private Color RandomColor() => Random.ColorHSV(0f, 1f, 0.6f, 1f, 0.8f, 1f);

    // ---------- API para otros objetos (solo servidor) ----------

    public void ServerRandomizeColor()
    {
        if (!IsServer) return;
        playerColor.Value = RandomColor();
    }

    public void ApplyKnockback(Vector3 direction, float strength)
    {
        if (!IsServer) return;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;
        knockback = direction.normalized * strength;
    }

    // ---------- Input ----------

    private void Update()
    {
        if (!IsOwner || Keyboard.current == null) return;

        var kb = Keyboard.current;
        float h = 0f, v = 0f;

        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;

        Vector2 input = new Vector2(h, v).normalized;

        if (input != lastSentInput)
        {
            lastSentInput = input;
            SubmitInputServerRpc(input);
        }

        if (kb.spaceKey.wasPressedThisFrame) JumpServerRpc();
        if (kb.cKey.wasPressedThisFrame) ChangeColorServerRpc();
        if (kb.fKey.wasPressedThisFrame) FireServerRpc();
        if (kb.eKey.wasPressedThisFrame) InteractServerRpc();
    }

    // ---------- RPCs ----------

    [ServerRpc]
    private void SubmitInputServerRpc(Vector2 input)
    {
        serverInput = Vector2.ClampMagnitude(input, 1f);
    }

    [ServerRpc]
    private void JumpServerRpc()
    {
        if (!IsGrounded()) return;

        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

        PlayJumpSoundClientRpc();
    }

    [ClientRpc]
    private void PlayJumpSoundClientRpc()
    {
        if (jumpSound != null && audioSource != null)
            audioSource.PlayOneShot(jumpSound);
    }

    [ServerRpc]
    private void ChangeColorServerRpc()
    {
        playerColor.Value = RandomColor();
    }

    [ServerRpc]
    private void FireServerRpc()
    {
        if (projectilePrefab == null || Time.time < nextFireTime) return;
        nextFireTime = Time.time + fireCooldown;

        Vector3 pos = transform.position + transform.forward * spawnOffset;
        GameObject go = Instantiate(projectilePrefab, pos, transform.rotation);

        go.GetComponent<Projectile>().Init(OwnerClientId);
        go.GetComponent<NetworkObject>().Spawn();
    }

    [ServerRpc]
    private void InteractServerRpc()
    {
        // Con objeto en las manos: lanzar
        if (held != null)
        {
            Vector3 dir = (transform.forward + Vector3.up * throwUpward).normalized;
            held.ServerRelease(dir * throwForce);
            held = null;
            return;
        }

        // Sin objeto: coger el más cercano que no esté cogido
        NetworkGrabbable target = FindClosestGrabbable();
        if (target != null && target.ServerGrab(NetworkObject))
            held = target;
    }

    private NetworkGrabbable FindClosestGrabbable()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, grabRange);
        NetworkGrabbable best = null;
        float bestDist = float.MaxValue;

        foreach (var hit in hits)
        {
            var g = hit.GetComponentInParent<NetworkGrabbable>();
            if (g == null || g.IsHeld) continue;

            float d = (g.transform.position - transform.position).sqrMagnitude;
            if (d < bestDist)
            {
                bestDist = d;
                best = g;
            }
        }
        return best;
    }

    // ---------- Física ----------

    private bool IsGrounded()
    {
        float distance = col.height / 2f + groundCheckDistance;
        return Physics.Raycast(transform.position, Vector3.down, distance, groundMask, QueryTriggerInteraction.Ignore);
    }

    private void FixedUpdate()
    {
        if (!IsServer) return;

        Vector3 moveDirection = new Vector3(serverInput.x, 0f, serverInput.y);
        Vector3 horizontal = moveDirection * speed + knockback;
        rb.linearVelocity = new Vector3(horizontal.x, rb.linearVelocity.y, horizontal.z);

        rb.angularVelocity = Vector3.zero;

        knockback = Vector3.MoveTowards(knockback, Vector3.zero, knockbackDecay * Time.fixedDeltaTime);

        if (moveDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
            Quaternion newRotation = Quaternion.RotateTowards(
                rb.rotation,
                targetRotation,
                rotationSpeed * Time.fixedDeltaTime
            );
            rb.MoveRotation(newRotation);
        }
    }
}