using UnityEngine;

// Pon este script en el PREFAB del jugador (junto a PlayerController).
// Calcula la velocidad y si esta en el suelo mirando como se mueve el objeto,
// asi funciona igual en el host y en los clientes sin enviar nada por red.
//
// Parametros que necesita el Animator Controller:
//   Speed    (Float)
//   Grounded (Bool)
public class PlayerAnimation : MonoBehaviour
{
    public Animator animator;               // si lo dejas vacio, busca uno en los hijos
    public float groundCheckDistance = 0.15f;
    public LayerMask groundMask = ~0;
    public float speedSmoothing = 15f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int GroundedHash = Animator.StringToHash("Grounded");

    private CapsuleCollider col;
    private Vector3 lastPosition;
    private float speed;

    private void Awake()
    {
        col = GetComponent<CapsuleCollider>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    private void OnEnable()
    {
        lastPosition = transform.position;
        speed = 0f;
    }

    private void Update()
    {
        if (animator == null || Time.deltaTime <= 0f) return;

        // Velocidad horizontal real, calculada con el movimiento entre frames
        Vector3 delta = transform.position - lastPosition;
        lastPosition = transform.position;
        delta.y = 0f;

        float target = delta.magnitude / Time.deltaTime;
        speed = Mathf.Lerp(speed, target, speedSmoothing * Time.deltaTime);

        animator.SetFloat(SpeedHash, speed);
        animator.SetBool(GroundedHash, IsGrounded());
    }

    private bool IsGrounded()
    {
        float distance = (col != null ? col.height / 2f : 1f) + groundCheckDistance;
        return Physics.Raycast(transform.position, Vector3.down, distance, groundMask,
                               QueryTriggerInteraction.Ignore);
    }
}