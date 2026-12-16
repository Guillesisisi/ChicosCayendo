using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public class PlayerName : NetworkBehaviour
{
    [SerializeField] private TMP_Text textoNombre;

    // Lo que escribió esta persona en el lobby (solo en su ordenador)
    public static string NombreLocal = "";

    // Todos la leen, solo el servidor la escribe
    public NetworkVariable<FixedString64Bytes> Nombre = new NetworkVariable<FixedString64Bytes>();

    public override void OnNetworkSpawn()
    {
        Nombre.OnValueChanged += AlCambiarNombre;

        if (IsServer)
            Nombre.Value = NombrePorDefecto();

        if (IsOwner)
            CambiarNombre(NombreLocal);

        ActualizarTexto();
    }

    public override void OnNetworkDespawn()
    {
        Nombre.OnValueChanged -= AlCambiarNombre;
    }

    // Lo llama el dueño del jugador
    public void CambiarNombre(string nuevo)
    {
        if (!IsOwner) return;

        nuevo = (nuevo ?? "").Trim();
        if (nuevo.Length > 15) nuevo = nuevo.Substring(0, 15);

        CambiarNombreServerRpc(nuevo);
    }

    [ServerRpc]
    private void CambiarNombreServerRpc(FixedString64Bytes nuevo)
    {
        Nombre.Value = nuevo.Length > 0 ? nuevo : NombrePorDefecto();
    }

    private FixedString64Bytes NombrePorDefecto()
    {
        return $"Player {OwnerClientId + 1}";
    }

    private void AlCambiarNombre(FixedString64Bytes anterior, FixedString64Bytes nuevo)
    {
        ActualizarTexto();
    }

    private void ActualizarTexto()
    {
        if (textoNombre == null) return;

        textoNombre.richText = false; // evita nombres con etiquetas como <size=500>
        textoNombre.text = Nombre.Value.ToString();
    }
}