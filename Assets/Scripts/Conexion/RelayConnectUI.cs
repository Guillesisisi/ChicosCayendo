using System.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.UI;

// Pon este script en cualquier objeto de la escena (por ejemplo, en el Canvas)
// y arrastra los elementos de tu Canvas a los campos del Inspector.
public class RelayCanvasMenu : MonoBehaviour
{
    [Header("Paneles")]
    public GameObject menuPanel;          // Panel con Crear partida / Unirse
    public GameObject hudPanel;           // Panel que se ve ya conectado (opcional)

    [Header("Menú principal")]
    public Button hostButton;
    public Button joinButton;
    public TMP_InputField codeInput;
    public TMP_Text statusText;           // opcional

    [Header("Panel conectado (opcional)")]
    public TMP_Text codeLabel;            // muestra el código del host
    public Button copyButton;
    public Button disconnectButton;

    [Header("Ajustes")]
    public int maxPlayers = 8;
    public Color normalColor = new Color(0.7f, 0.75f, 0.85f);
    public Color errorColor = new Color(0.95f, 0.35f, 0.4f);

    private string currentCode = "";

    private void Start()
    {
        if (hostButton) hostButton.onClick.AddListener(HostGame);
        if (joinButton) joinButton.onClick.AddListener(JoinGame);
        if (copyButton) copyButton.onClick.AddListener(CopyCode);
        if (disconnectButton) disconnectButton.onClick.AddListener(Disconnect);

        if (codeInput)
        {
            codeInput.characterLimit = 8;
            codeInput.onValueChanged.AddListener(v =>
            {
                string up = v.ToUpper();
                if (up != v) codeInput.SetTextWithoutNotify(up);
            });
        }

        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;

        SetStatus("", false);
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
    }

    private void OnClientDisconnected(ulong id)
    {
        var nm = NetworkManager.Singleton;
        if (nm != null && !nm.IsServer)
            SetStatus("Desconectado de la partida", true);
    }

    // Muestra el menú o el panel de partida según el estado de la red
    private void Update()
    {
        var nm = NetworkManager.Singleton;
        if (nm == null) return;

        bool connected = nm.IsListening;

        if (menuPanel && menuPanel.activeSelf == connected) menuPanel.SetActive(!connected);
        if (hudPanel && hudPanel.activeSelf != connected) hudPanel.SetActive(connected);

        if (connected)
        {
            if (codeLabel)
                codeLabel.text = nm.IsHost ? "Código: " + currentCode
                                           : (nm.IsConnectedClient ? "Conectado" : "Conectando...");
            if (copyButton) copyButton.gameObject.SetActive(nm.IsHost);
        }
    }

    // ---------- Relay ----------

    private async Task EnsureSignedIn()
    {
        if (UnityServices.State == ServicesInitializationState.Uninitialized)
            await UnityServices.InitializeAsync();

        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    private async void HostGame()
    {
        SetBusy(true);
        SetStatus("Creando partida...", false);
        try
        {
            await EnsureSignedIn();

            Allocation alloc = await RelayService.Instance.CreateAllocationAsync(maxPlayers - 1);
            currentCode = await RelayService.Instance.GetJoinCodeAsync(alloc.AllocationId);

            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            transport.SetRelayServerData(new RelayServerData(alloc, "dtls"));

            if (!NetworkManager.Singleton.StartHost())
                SetStatus("No se pudo iniciar el host", true);
            else
                SetStatus("", false);
        }
        catch (System.Exception e)
        {
            SetStatus("Error: " + e.Message, true);
            Debug.LogException(e);
        }
        SetBusy(false);
    }

    private async void JoinGame()
    {
        string code = codeInput ? codeInput.text.Trim().ToUpper() : "";
        if (code.Length == 0)
        {
            SetStatus("Escribe el código de la partida", true);
            return;
        }

        SetBusy(true);
        SetStatus("Conectando...", false);
        try
        {
            await EnsureSignedIn();

            JoinAllocation join = await RelayService.Instance.JoinAllocationAsync(code);

            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            transport.SetRelayServerData(new RelayServerData(join, "dtls"));

            if (!NetworkManager.Singleton.StartClient())
                SetStatus("No se pudo iniciar el cliente", true);
            else
                SetStatus("", false);
        }
        catch (System.Exception e)
        {
            SetStatus("Código inválido o sin conexión", true);
            Debug.LogException(e);
        }
        SetBusy(false);
    }

    private void CopyCode()
    {
        GUIUtility.systemCopyBuffer = currentCode;
        SetStatus("Código copiado", false);
    }

    private void Disconnect()
    {
        NetworkManager.Singleton.Shutdown();
        currentCode = "";
        SetStatus("", false);
    }

    // ---------- Utilidades ----------

    private void SetBusy(bool busy)
    {
        if (hostButton) hostButton.interactable = !busy;
        if (joinButton) joinButton.interactable = !busy;
    }

    private void SetStatus(string msg, bool error)
    {
        if (!statusText) return;
        statusText.text = msg;
        statusText.color = error ? errorColor : normalColor;
    }
}