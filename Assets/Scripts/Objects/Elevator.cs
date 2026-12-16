using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using DG.Tweening;

[RequireComponent(typeof(Rigidbody))]
public class Elevator : NetworkBehaviour
{
    [SerializeField] private float alturaSubida = 10f;
    [SerializeField] private float duracionSubida = 5f;
    [SerializeField] private float esperaCambioEscena = 3f;
    [SerializeField] private string siguienteEscena = "LavaLevel";

    // IDs de los clientes cuyo jugador está dentro (sin duplicados)
    private readonly HashSet<ulong> jugadoresDentro = new HashSet<ulong>();
    private Rigidbody rb;
    private bool activado;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
            NetworkManager.OnClientDisconnectCallback += OnClienteDesconectado;
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer)
            NetworkManager.OnClientDisconnectCallback -= OnClienteDesconectado;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer || activado || !other.CompareTag("Player")) return;

        NetworkObject jugador = other.GetComponentInParent<NetworkObject>();
        if (jugador == null) return;

        jugadoresDentro.Add(jugador.OwnerClientId);
        ComprobarJugadores();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsServer || activado || !other.CompareTag("Player")) return;

        NetworkObject jugador = other.GetComponentInParent<NetworkObject>();
        if (jugador == null) return;

        jugadoresDentro.Remove(jugador.OwnerClientId);
    }

    private void OnClienteDesconectado(ulong clientId)
    {
        jugadoresDentro.Remove(clientId);
        if (!activado) ComprobarJugadores(clientId);
    }

    private void ComprobarJugadores(ulong? idIgnorado = null)
    {
        if (jugadoresDentro.Count == 0) return;

        // Todos los clientes conectados tienen que estar dentro
        foreach (ulong id in NetworkManager.ConnectedClientsIds)
        {
            if (id == idIgnorado) continue;
            if (!jugadoresDentro.Contains(id)) return;
        }

        activado = true;
        StartCoroutine(SubirYCambiarEscena());
    }

    private IEnumerator SubirYCambiarEscena()
    {
        rb.DOMove(transform.position + Vector3.up * alturaSubida, duracionSubida)
          .SetEase(Ease.InCubic)
          .SetUpdate(UpdateType.Fixed)
          .SetLink(gameObject);

        yield return new WaitForSeconds(esperaCambioEscena);

        // El servidor carga la escena y los clientes le siguen
        NetworkManager.SceneManager.LoadScene(siguienteEscena, LoadSceneMode.Single);
    }
}