using TMPro;
using Unity.Netcode;
using UnityEngine;

public class NombreLobbyUI : MonoBehaviour
{
    [SerializeField] private TMP_InputField campoNombre;

    private void Start()
    {
        campoNombre.characterLimit = 15;
        campoNombre.text = PlayerName.NombreLocal;
        campoNombre.onValueChanged.AddListener(GuardarNombre);
        campoNombre.onEndEdit.AddListener(EnviarNombre);
    }

    private void GuardarNombre(string nombre)
    {
        PlayerName.NombreLocal = nombre;
    }

    // Si ya estás conectado, actualiza tu jugador
    private void EnviarNombre(string nombre)
    {
        NetworkManager red = NetworkManager.Singleton;
        if (red == null || !red.IsConnectedClient) return;

        NetworkObject jugador = red.LocalClient.PlayerObject;
        if (jugador != null && jugador.TryGetComponent(out PlayerName playerName))
            playerName.CambiarNombre(nombre);
    }
}