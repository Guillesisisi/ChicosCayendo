using DG.Tweening;
using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Martillo : NetworkBehaviour
{
    public float swingTime;
    public float swingDegrees;

    private void Awake()
    {
        GetComponent<Rigidbody>().isKinematic = true;
    }

    private void Start()
    {
        transform.DOLocalRotate(new Vector3(swingDegrees, 0, 0), swingTime).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
    }

}