using System.Collections;
using UnityEngine;

/// <summary>
/// Va en el PERSONAJE. Acelera la animación de caminar durante unos segundos
/// y después vuelve todo a la normalidad.
///
/// Configuración:
/// 1. Añade este script al personaje (el objeto raíz que tiene el collider/Rigidbody).
/// 2. En el Animator Controller crea un parámetro Float llamado "WalkSpeedMultiplier"
///    con valor por defecto 1.
/// 3. En el estado de caminar/correr: Inspector > Speed > marca "Multiplier"
///    (Parameter) y elige "WalkSpeedMultiplier".
/// </summary>
public class SpeedBoostEffect : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Animator animator;

    [Header("Power up")]
    [SerializeField] private string speedParameter = "WalkSpeedMultiplier";
    [SerializeField] private float animationMultiplier = 1.8f; // 1 = normal, 2 = el doble de rápido
    [SerializeField] private float duration = 5f;

    [Header("Opcional")]
    [Tooltip("Déjalo en 1 si solo quieres acelerar la animación. " +
             "Si quieres que además se mueva más rápido, súbelo y multiplica tu velocidad por MovementMultiplier.")]
    [SerializeField] private float movementMultiplier = 1f;

    /// <summary>Tu script de movimiento puede multiplicar su velocidad por este valor.</summary>
    public float MovementMultiplier { get; private set; } = 1f;

    public bool IsActive { get; private set; }

    private int speedHash;
    private Coroutine routine;

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        speedHash = Animator.StringToHash(speedParameter);
    }

    /// <summary>Activa el power up. Si ya estaba activo, reinicia los 5 segundos (no se acumula).</summary>
    public void Activate()
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(BoostRoutine());
    }

    private IEnumerator BoostRoutine()
    {
        IsActive = true;
        animator.SetFloat(speedHash, animationMultiplier);
        MovementMultiplier = movementMultiplier;

        yield return new WaitForSeconds(duration);

        ResetBoost();
    }

    private void ResetBoost()
    {
        animator.SetFloat(speedHash, 1f);
        MovementMultiplier = 1f;
        IsActive = false;
        routine = null;
    }

    private void OnDisable()
    {
        if (IsActive && animator != null) ResetBoost();
    }
}