using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using DG.Tweening;


public class Elevator : NetworkBehaviour
{
    [SerializeField] private List<GameObject> PlayersList = new List<GameObject>();

    Rigidbody rb;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer) return;

        if (other.CompareTag("Player"))
        {
            PlayersList.Add( other.gameObject);
            CheckPlayersNumber();
        }

    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsServer) return;

        if (other.CompareTag("Player"))
        {
            PlayersList.Remove(other.gameObject);
        }

    }

    private void CheckPlayersNumber()
    {
        //obtener numero de players del lobby, si es igual al numero de Players en el ascensor empieza el juego
        if (PlayersList.Count == 1) DoAnimation();
    }

    private void DoAnimation()
    {
        rb.DOMove((transform.position + new Vector3(0,10, 0)), 5).SetEase(Ease.InCubic);
        //llamar al cambio de escena
    }

}
