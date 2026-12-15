using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class Lava : NetworkBehaviour
{
    [SerializeField] private Transform StartPoint;
    [SerializeField] private float LavaVelocity;

    [SerializeField] private List<GameObject> checkPointList = new List<GameObject>();
    Transform currentCheckpoint;

    private Rigidbody rb;

    private void Awake()
    {
        if (!IsServer) return;
        rb = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        if (!IsServer) return;
        AsignCurrentCheckpoint();
    }

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;

        transform.position = StartPoint.position;
    }

    private void FixedUpdate()
    {
        if (!IsServer) return;

        rb.linearVelocity = Vector3.up * LavaVelocity;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer) return;

        if (other.CompareTag("Player"))
        {
            other.gameObject.transform.position = currentCheckpoint.position;
        }

    }

    public void RemoveCheckpoint(GameObject checkpointToRemove)
    {
        checkPointList.Remove(checkpointToRemove);
        AsignCurrentCheckpoint();
    }

    private void AsignCurrentCheckpoint()
    {
        currentCheckpoint = checkPointList[checkPointList.Count - 1].transform;
    }
}