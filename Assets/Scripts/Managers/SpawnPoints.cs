using System.Collections.Generic;
using UnityEngine;

public class SpawnPoints : MonoBehaviour
{
    public static SpawnPoints Instance { get; private set; }

    [SerializeField] private List<Transform> spawnPoints = new List<Transform>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public Vector3 GetRandomSpawn()
    {
        if (spawnPoints.Count == 0)
        {
            Debug.LogWarning("No quedan SpawnPoints disponibles.");
            return Vector3.zero;
        }

        int randomIndex = Random.Range(0, spawnPoints.Count);

        Vector3 spawnPosition = spawnPoints[randomIndex].position;

        spawnPoints.RemoveAt(randomIndex);

        return spawnPosition;
    }

}