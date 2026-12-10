using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

public class LanConnectUI : MonoBehaviour
{
    public ushort port = 7777;

    private string input = "";
    private string status = "";
    private string localIp = "";
    private string localCode = "";

    private const string Chars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    private void Start()
    {
        localIp = GetLocalIPv4();
        localCode = IpToCode(localIp);
    }

    private void OnGUI()
    {
        var nm = NetworkManager.Singleton;
        if (nm == null)
        {
            GUILayout.Label("No hay NetworkManager en la escena");
            return;
        }

        GUILayout.BeginArea(new Rect(20, 20, 320, 360));

        if (!nm.IsListening)
        {
            if (GUILayout.Button("Crear partida (Host)", GUILayout.Height(40)))
            {
                var t = nm.GetComponent<UnityTransport>();
                t.SetConnectionData("127.0.0.1", port, "0.0.0.0");
                if (!nm.StartHost()) status = "No se pudo iniciar el host";
                else status = "";
            }

            GUILayout.Space(15);
            GUILayout.Label("IP o código del host:");
            input = GUILayout.TextField(input, 20);

            if (GUILayout.Button("Unirse", GUILayout.Height(40)))
            {
                string ip = ResolveInput(input);
                if (ip == null)
                {
                    status = "IP o código no válido";
                }
                else
                {
                    var t = nm.GetComponent<UnityTransport>();
                    t.SetConnectionData(ip, port);
                    status = nm.StartClient() ? "Conectando a " + ip + "..." : "No se pudo iniciar el cliente";
                }
            }
        }
        else
        {
            if (nm.IsHost)
            {
                GUILayout.Label("Eres el HOST");
                GUILayout.Label("IP:  " + localIp);
                GUILayout.Label("CÓDIGO:  " + localCode);
            }
            else
            {
                GUILayout.Label(nm.IsConnectedClient ? "Conectado como CLIENTE" : "Conectando...");
            }

            if (GUILayout.Button("Desconectar", GUILayout.Height(40)))
                nm.Shutdown();
        }

        GUILayout.Label(status);
        GUILayout.EndArea();
    }

    // ---------- Utilidades ----------

    // Acepta una IP (192.168.1.35) o un código (base 36)
    private string ResolveInput(string text)
    {
        text = text.Trim();
        if (text.Length == 0) return null;

        if (text.Contains("."))
            return IPAddress.TryParse(text, out _) ? text : null;

        return CodeToIp(text.ToUpper());
    }

    private static string GetLocalIPv4()
    {
        try
        {
            using (var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0))
            {
                s.Connect("8.8.8.8", 65530); // no envía nada, solo elige la interfaz
                return ((IPEndPoint)s.LocalEndPoint).Address.ToString();
            }
        }
        catch
        {
            foreach (var ip in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
                if (ip.AddressFamily == AddressFamily.InterNetwork)
                    return ip.ToString();
            return "127.0.0.1";
        }
    }

    private static string IpToCode(string ip)
    {
        byte[] b = IPAddress.Parse(ip).GetAddressBytes();
        ulong v = ((ulong)b[0] << 24) | ((ulong)b[1] << 16) | ((ulong)b[2] << 8) | b[3];
        if (v == 0) return "0";

        var sb = new StringBuilder();
        while (v > 0)
        {
            sb.Insert(0, Chars[(int)(v % 36)]);
            v /= 36;
        }
        return sb.ToString();
    }

    private static string CodeToIp(string code)
    {
        ulong v = 0;
        foreach (char c in code)
        {
            int i = Chars.IndexOf(c);
            if (i < 0) return null;
            v = v * 36 + (ulong)i;
        }
        if (v > uint.MaxValue) return null;

        return $"{(v >> 24) & 255}.{(v >> 16) & 255}.{(v >> 8) & 255}.{v & 255}";
    }
}