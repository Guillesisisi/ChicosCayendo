using UnityEngine;

/// <summary>
/// Plataforma que se mueve siempre en horizontal alrededor de su posición inicial (el centro):
/// centro -> 2 a la derecha -> centro -> 2 a la izquierda -> centro -> ...
/// No detecta personajes: los arrastra la propia física (fricción).
///
/// Configuración:
/// 1. Añade este script a la plataforma.
/// 2. La plataforma necesita un Collider sólido. El Rigidbody se añade solo (kinematic).
/// 3. Los personajes deben usar Rigidbody y la plataforma un Physic Material con fricción alta.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class MovingPlatform : MonoBehaviour
{
    [SerializeField] private Vector3 direction = Vector3.right; // eje de movimiento
    [SerializeField] private float amplitude = 2f;              // unidades a cada lado del centro
    [SerializeField] private float speed = 1.5f;                // lento: 1 - 2 va bien

    private Rigidbody rb;
    private Vector3 centerPos;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        centerPos = transform.position;
    }

    private void FixedUpdate()
    {
        // PingPong va de -amplitude a +amplitude y vuelta.
        // Sumar "amplitude" al tiempo hace que arranque en el centro, yendo hacia la derecha.
        float offset = Mathf.PingPong(Time.time * speed + amplitude, 2f * amplitude) - amplitude;
        rb.MovePosition(centerPos + direction.normalized * offset);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 c = Application.isPlaying ? centerPos : transform.position;
        Vector3 d = direction.normalized * amplitude;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(c - d, c + d);
        Gizmos.DrawWireSphere(c - d, 0.2f);
        Gizmos.DrawWireSphere(c + d, 0.2f);
        Gizmos.DrawWireSphere(c, 0.1f);
    }
}