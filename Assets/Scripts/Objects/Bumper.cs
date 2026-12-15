using DG.Tweening;
using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Bumper : NetworkBehaviour
{
    public float force = 12f;
    public float bounceTime;

    private void Awake()
    {
        GetComponent<Rigidbody>().isKinematic = true;
    }

    private void OnCollisionEnter(Collision collision)
    {
        Debug.Log("Colisión detectada");

        if (!IsServer) return;

        Debug.Log("Soy el servidor");


        var player = collision.collider.GetComponentInParent<PlayerCC>();
        if (player == null)
        {
            Debug.Log("player vacio");
            return;
        }
       
        Vector3 dir = player.transform.position - transform.position;
        player.ApplyKnockback(dir, force);

        transform.DOKill();
        
        Vector3 originalScale = transform.localScale;

        Sequence sequence = DOTween.Sequence();
        sequence.Append(transform.DOScale(1.2f, bounceTime).SetEase(Ease.InExpo));
        sequence.Append(transform.DOScale(originalScale, bounceTime * 7).SetEase(Ease.OutBounce));

    }
}