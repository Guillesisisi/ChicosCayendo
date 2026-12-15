using UnityEngine;

/// <summary>
/// Va en el OBJETO que se recoge. Bota suavemente y gira (mini idle).
/// Al tocarlo un personaje con SpeedBoostEffect, activa el power up y desaparece.
///
/// Configuración:
/// 1. Crea el objeto (esfera, modelo, etc.) y añade este script.
/// 2. Necesita un Collider; el script lo pone en "Is Trigger" automáticamente.
/// 3. El personaje debe tener SpeedBoostEffect y un Rigidbody o CharacterController.
/// </summary>
[RequireComponent(typeof(Collider))]
public class SpeedBoostPickup : MonoBehaviour
{
    [Header("Mini idle")]
    [SerializeField] private float bobHeight = 0.15f;   // cuánto sube y baja
    [SerializeField] private float bobSpeed = 3f;       // rapidez del bote
    [SerializeField] private float rotateSpeed = 90f;   // grados/segundo (0 = no gira)

    private Vector3 startPos;
    private float phase;

    private void Start()
    {
        GetComponent<Collider>().isTrigger = true;
        startPos = transform.position;
        phase = Random.value * Mathf.PI * 2f; // para que varios objetos no boten a la vez
    }

    private void Update()
    {
        float offset = Mathf.Sin(Time.time * bobSpeed + phase) * bobHeight;
        transform.position = startPos + Vector3.up * offset;
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        SpeedBoostEffect effect = other.GetComponentInParent<SpeedBoostEffect>();
        if (effect == null) return;

        effect.Activate();
        Destroy(gameObject);
    }
}