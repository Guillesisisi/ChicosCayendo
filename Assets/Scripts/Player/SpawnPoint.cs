using System.Collections.Generic;
using UnityEngine;

public class SpawnPoint : MonoBehaviour
{
    public static readonly List<SpawnPoint> All = new List<SpawnPoint>();
    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);
}