using DG.Tweening;
using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Martillo : NetworkBehaviour
{
    public float force = 12f;
    public float bounceTime;

    private void Awake()
    {
        GetComponent<Rigidbody>().isKinematic = true;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!IsServer) return;

        var player = collision.collider.GetComponentInParent<PlayerController>();
        if (player == null) return;
       
        Vector3 dir = player.transform.position - transform.position;
        player.ApplyKnockback(dir, force);
        
        transform.DOKill();
        
        Vector3 originalScale = transform.localScale;

        Sequence sequence = DOTween.Sequence();
        sequence.Append(transform.DOScale(1.1f, bounceTime).SetEase(Ease.InExpo));
        sequence.Append(transform.DOScale(originalScale, bounceTime * 7).SetEase(Ease.OutBounce));
        

    }
}