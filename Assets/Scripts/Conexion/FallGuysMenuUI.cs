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
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Sustituye a RelayMenuUI. Ponlo en un GameObject vacío (y quita el RelayMenuUI).
// Menú y HUD estilo Fall Guys: colores vivos, botones "gordos" con relieve,
// formas flotando de fondo y animaciones con rebote. Todo se construye por código.
public class FallGuysMenuUI : MonoBehaviour
{
    [Header("Textos")]
    public string gameTitle = "MI JUEGO";
    public string subtitle = "¡Prepárate para el caos!";
    public int maxPlayers = 8;

    [Header("Fuente (opcional, recomendado una fuente redondeada y gorda)")]
    public TMP_FontAsset font;

    [Header("Fondo")]
    public Color bgTopColor = new Color(0.45f, 0.25f, 0.95f, 1f);
    public Color bgBottomColor = new Color(1.00f, 0.35f, 0.70f, 1f);

    [Header("Colores")]
    public Color cardColor = new Color(1.00f, 0.98f, 0.94f, 1f);
    public Color outlineColor = new Color(0.17f, 0.08f, 0.38f, 1f);
    public Color titleColor = new Color(1.00f, 0.87f, 0.15f, 1f);
    public Color primaryColor = new Color(1.00f, 0.30f, 0.55f, 1f);
    public Color secondaryColor = new Color(0.10f, 0.75f, 1.00f, 1f);
    public Color dangerColor = new Color(1.00f, 0.38f, 0.25f, 1f);
    public Color fieldColor = new Color(0.92f, 0.90f, 0.99f, 1f);
    public Color textColor = new Color(0.17f, 0.08f, 0.38f, 1f);
    public Color mutedTextColor = new Color(0.45f, 0.38f, 0.65f, 1f);

    private Sprite rounded, pill, circle;
    private GameObject menuRoot, hudRoot;
    private RectTransform column, titleRT;
    private RectTransform[] hudPop;
    private TMP_InputField codeInput;
    private TMP_Text statusText, hudCodeText, hudPlayersText, copyLabel;
    private Button hostButton, joinButton, copyButton;

    private string currentCode = "";
    private bool busy;
    private float menuT, hudT, copiedUntil;

    // ------------------------------------------------------------
    // Inicio
    // ------------------------------------------------------------

    private void Start()
    {
        rounded = MakeRoundedSprite(64, 26);
        pill = MakeRoundedSprite(64, 32);
        circle = MakeRoundedSprite(128, 64);
        EnsureEventSystem();
        BuildUI();

        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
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

    private void Update()
    {
        var nm = NetworkManager.Singleton;
        if (menuRoot == null) return;
        float dt = Time.unscaledDeltaTime;

        bool connected = nm != null && nm.IsListening;
        if (menuRoot.activeSelf == connected)
        {
            menuRoot.SetActive(!connected);
            hudRoot.SetActive(connected);
            menuT = 0f;
            hudT = 0f;
        }

        if (!connected)
        {
            // Entrada con rebote + título "respirando"
            menuT += dt;
            column.localScale = Vector3.one * EaseOutBack(Mathf.Clamp01(menuT / 0.6f));

            float t = Time.unscaledTime;
            titleRT.localRotation = Quaternion.Euler(0f, 0f, -3f + Mathf.Sin(t * 1.6f) * 2f);
            titleRT.localScale = Vector3.one * (1f + Mathf.Sin(t * 2.4f) * 0.03f);
        }
        else
        {
            hudT += dt;
            for (int i = 0; i < hudPop.Length; i++)
            {
                float k = Mathf.Clamp01((hudT - i * 0.1f) / 0.5f);
                hudPop[i].localScale = Vector3.one * EaseOutBack(k);
            }

            hudCodeText.text = currentCode;
            copyLabel.text = Time.unscaledTime < copiedUntil ? "¡LISTO!" : "COPIAR";

            if (nm.IsHost)
                hudPlayersText.text = "JUGADORES  " + nm.ConnectedClientsIds.Count + "/" + maxPlayers;
            else
                hudPlayersText.text = nm.IsConnectedClient ? "CONECTADO" : "CONECTANDO...";
        }
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3) + c1 * Mathf.Pow(t - 1f, 2);
    }

    // ------------------------------------------------------------
    // Relay
    // ------------------------------------------------------------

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
        string code = codeInput.text.Trim().ToUpper();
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

            currentCode = code;
            if (!NetworkManager.Singleton.StartClient())
            {
                currentCode = "";
                SetStatus("No se pudo iniciar el cliente", true);
            }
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

    private void Disconnect()
    {
        NetworkManager.Singleton.Shutdown();
        currentCode = "";
        SetStatus("", false);
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void SetBusy(bool value)
    {
        busy = value;
        if (hostButton != null) hostButton.interactable = !busy;
        if (joinButton != null) joinButton.interactable = !busy;
    }

    private void SetStatus(string msg, bool error)
    {
        if (statusText == null) return;
        statusText.text = msg;
        statusText.color = error ? dangerColor : mutedTextColor;
    }

    // ------------------------------------------------------------
    // Construcción de la UI
    // ------------------------------------------------------------

    private void BuildUI()
    {
        var canvasGO = new GameObject("FallGuysCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        BuildMenu(canvasGO.transform);
        BuildHud(canvasGO.transform);
    }

    private void BuildMenu(Transform parent)
    {
        // Fondo degradado a pantalla completa
        menuRoot = new GameObject("Menu", typeof(RectTransform), typeof(Image));
        menuRoot.transform.SetParent(parent, false);
        var bgRT = menuRoot.GetComponent<RectTransform>();
        Stretch(bgRT, 0);
        var bg = menuRoot.GetComponent<Image>();
        bg.sprite = MakeGradientSprite(bgTopColor, bgBottomColor);
        bg.type = Image.Type.Simple;

        BuildFloaters(bgRT);

        // Columna central: título + tarjeta
        var colGO = new GameObject("Column", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        colGO.transform.SetParent(menuRoot.transform, false);
        column = colGO.GetComponent<RectTransform>();
        column.anchorMin = column.anchorMax = column.pivot = new Vector2(0.5f, 0.5f);
        column.sizeDelta = new Vector2(700, 0);
        column.localScale = Vector3.zero;

        var colLayout = colGO.GetComponent<VerticalLayoutGroup>();
        colLayout.spacing = 8;
        colLayout.childAlignment = TextAnchor.UpperCenter;
        colLayout.childControlWidth = true;
        colLayout.childControlHeight = true;
        colLayout.childForceExpandWidth = true;
        colLayout.childForceExpandHeight = false;
        colGO.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        titleRT = MakeTitle(colGO.transform, gameTitle);
        MakeText(colGO.transform, subtitle, 30, Color.white, FontStyles.Bold,
            TextAlignmentOptions.Center, 44, 0, true);
        MakeSpacer(colGO.transform, 14);

        // Tarjeta
        RectTransform cardOuter;
        var card = MakeFramedPanel(colGO.transform, "Card", rounded, cardColor, outlineColor, 8,
            false, new RectOffset(44, 44, 40, 40), 16, false, out cardOuter);

        hostButton = MakeButton(card, "CREAR PARTIDA", primaryColor, 84, HostGame, 0, 38);

        MakeSpacer(card, 2);
        MakeText(card, "o únete con un código", 24, mutedTextColor, FontStyles.Bold,
            TextAlignmentOptions.Center, 32);

        codeInput = MakeInputField(card, "CÓDIGO", 80);
        joinButton = MakeButton(card, "UNIRSE", secondaryColor, 84, JoinGame, 0, 38);

        statusText = MakeText(card, "", 24, mutedTextColor, FontStyles.Bold,
            TextAlignmentOptions.Center, 40);

        // En WebGL no se puede cerrar la pestaña desde el juego, así que no se muestra
#if !UNITY_WEBGL
        MakeButton(card, "SALIR DEL JUEGO", dangerColor, 68, QuitGame, 0, 28);
#endif
    }

    private void BuildFloaters(RectTransform area)
    {
        Color[] palette =
        {
            new Color(1.00f, 0.87f, 0.15f),
            new Color(0.10f, 0.75f, 1.00f),
            new Color(1f, 1f, 1f),
            new Color(1.00f, 0.60f, 0.85f)
        };

        for (int i = 0; i < 16; i++)
        {
            var go = new GameObject("Floater", typeof(RectTransform), typeof(Image), typeof(Floater));
            go.transform.SetParent(area, false);

            var img = go.GetComponent<Image>();
            img.sprite = (i % 2 == 0) ? circle : rounded;
            img.type = Image.Type.Simple;
            img.raycastTarget = false;
            Color c = palette[Random.Range(0, palette.Length)];
            c.a = Random.Range(0.12f, 0.28f);
            img.color = c;

            float s = Random.Range(70f, 230f);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(s, s);
            rt.anchoredPosition = new Vector2(Random.Range(-960f, 960f), Random.Range(-600f, 600f));
            rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            var f = go.GetComponent<Floater>();
            f.area = area;
            f.speed = Random.Range(18f, 60f);
            f.spin = Random.Range(-25f, 25f);
            f.phase = Random.value * 6.28f;
        }
    }

    private void BuildHud(Transform parent)
    {
        hudRoot = new GameObject("Hud", typeof(RectTransform));
        hudRoot.transform.SetParent(parent, false);
        Stretch(hudRoot.GetComponent<RectTransform>(), 0);

        // Izquierda: jugadores
        RectTransform leftOuter;
        var left = MakeFramedPanel(hudRoot.transform, "Players", pill, cardColor, outlineColor, 6,
            true, new RectOffset(30, 30, 10, 10), 12, true, out leftOuter);
        leftOuter.anchorMin = leftOuter.anchorMax = leftOuter.pivot = new Vector2(0f, 1f);
        leftOuter.anchoredPosition = new Vector2(30, -30);
        hudPlayersText = MakeText(left, "", 30, textColor, FontStyles.Bold,
            TextAlignmentOptions.Center, 52, 290);

        // Centro: código de sala
        RectTransform centerOuter;
        var center = MakeFramedPanel(hudRoot.transform, "Code", pill, cardColor, outlineColor, 6,
            true, new RectOffset(30, 14, 10, 10), 14, true, out centerOuter);
        centerOuter.anchorMin = centerOuter.anchorMax = centerOuter.pivot = new Vector2(0.5f, 1f);
        centerOuter.anchoredPosition = new Vector2(0, -30);
        MakeText(center, "SALA", 24, mutedTextColor, FontStyles.Bold, TextAlignmentOptions.Center, 52, 80);
        hudCodeText = MakeText(center, "", 42, primaryColor, FontStyles.Bold,
            TextAlignmentOptions.Center, 52, 240);
        copyButton = MakeButton(center, "COPIAR", secondaryColor, 64, () =>
        {
            GUIUtility.systemCopyBuffer = currentCode;
            copiedUntil = Time.unscaledTime + 1.5f;
        }, 170, 24);
        copyLabel = copyButton.GetComponentInChildren<TMP_Text>();

        // Derecha: salir
        var holder = new GameObject("LeaveHolder", typeof(RectTransform));
        holder.transform.SetParent(hudRoot.transform, false);
        var holderRT = holder.GetComponent<RectTransform>();
        holderRT.anchorMin = holderRT.anchorMax = holderRT.pivot = new Vector2(1f, 1f);
        holderRT.anchoredPosition = new Vector2(-30, -30);
        holderRT.sizeDelta = new Vector2(200, 76);

        var leave = MakeButton(holder.transform, "SALIR", dangerColor, 76, Disconnect, 0, 30);
        Stretch(leave.GetComponent<RectTransform>(), 0);

        hudPop = new[] { leftOuter, centerOuter, holderRT };
        hudRoot.SetActive(false);
    }

    // ------------------------------------------------------------
    // Helpers de UI
    // ------------------------------------------------------------

    private void ApplyFont(TMP_Text t)
    {
        if (font != null) t.font = font;
    }

    private TMP_Text MakeText(Transform parent, string content, float size, Color color,
        FontStyles style, TextAlignmentOptions align, float height, float width = 0, bool outline = false)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        go.transform.SetParent(parent, false);

        var t = go.GetComponent<TextMeshProUGUI>();
        ApplyFont(t);
        t.text = content;
        t.fontSize = size;
        t.color = color;
        t.fontStyle = style;
        t.alignment = align;
        t.raycastTarget = false;
        if (outline)
        {
            t.outlineWidth = 0.22f;
            t.outlineColor = (Color32)outlineColor;
        }

        var le = go.GetComponent<LayoutElement>();
        le.preferredHeight = height;
        if (width > 0) le.preferredWidth = width;
        return t;
    }

    // Título grande con borde grueso y sombra, para que parezca un logo
    private RectTransform MakeTitle(Transform parent, string content)
    {
        var go = new GameObject("Title", typeof(RectTransform), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        go.GetComponent<LayoutElement>().preferredHeight = 140;

        var shadow = MakeText(go.transform, content, 96, outlineColor, FontStyles.Bold,
            TextAlignmentOptions.Center, 0, 0, true);
        shadow.outlineWidth = 0.35f;
        shadow.enableAutoSizing = true;
        shadow.fontSizeMin = 36;
        shadow.fontSizeMax = 96;
        Stretch(shadow.rectTransform, 0);
        shadow.rectTransform.anchoredPosition = new Vector2(0, -8);

        var front = MakeText(go.transform, content, 96, titleColor, FontStyles.Bold,
            TextAlignmentOptions.Center, 0, 0, true);
        front.outlineWidth = 0.35f;
        front.enableAutoSizing = true;
        front.fontSizeMin = 36;
        front.fontSizeMax = 96;
        Stretch(front.rectTransform, 0);

        return go.GetComponent<RectTransform>();
    }

    private void MakeSpacer(Transform parent, float height)
    {
        var go = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        go.GetComponent<LayoutElement>().preferredHeight = height;
    }

    // Panel con borde oscuro y un poco más grueso abajo (efecto relieve).
    // Devuelve el contenedor interior, donde se añaden los hijos.
    private RectTransform MakeFramedPanel(Transform parent, string name, Sprite sprite, Color fill, Color outline,
        float border, bool horizontal, RectOffset padding, float spacing, bool fit, out RectTransform outer)
    {
        var outerGO = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        outerGO.transform.SetParent(parent, false);
        outer = outerGO.GetComponent<RectTransform>();

        var oImg = outerGO.GetComponent<Image>();
        oImg.sprite = sprite;
        oImg.type = Image.Type.Sliced;
        oImg.color = outline;

        int b = Mathf.RoundToInt(border);
        var ovlg = outerGO.GetComponent<VerticalLayoutGroup>();
        ovlg.padding = new RectOffset(b, b, b, b + 8);
        ovlg.childControlWidth = true;
        ovlg.childControlHeight = true;
        ovlg.childForceExpandWidth = true;
        ovlg.childForceExpandHeight = true;

        if (fit)
        {
            var f = outerGO.AddComponent<ContentSizeFitter>();
            f.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        var innerGO = new GameObject("Inner", typeof(RectTransform), typeof(Image));
        innerGO.transform.SetParent(outerGO.transform, false);
        var iImg = innerGO.GetComponent<Image>();
        iImg.sprite = sprite;
        iImg.type = Image.Type.Sliced;
        iImg.color = fill;

        HorizontalOrVerticalLayoutGroup g;
        if (horizontal) g = innerGO.AddComponent<HorizontalLayoutGroup>();
        else g = innerGO.AddComponent<VerticalLayoutGroup>();
        g.padding = padding;
        g.spacing = spacing;
        g.childAlignment = horizontal ? TextAnchor.MiddleCenter : TextAnchor.UpperCenter;
        g.childControlWidth = true;
        g.childControlHeight = true;
        g.childForceExpandWidth = !horizontal;
        g.childForceExpandHeight = false;

        return innerGO.GetComponent<RectTransform>();
    }

    // Botón "gordo": cara de color + base oscura. Al pulsarlo se hunde, al pasar el ratón crece.
    private Button MakeButton(Transform parent, string label, Color color, float height,
        UnityEngine.Events.UnityAction onClick, float width = 0, float fontSize = 34)
    {
        const float depth = 10f;

        var go = new GameObject(label + "Button", typeof(RectTransform), typeof(Image),
            typeof(Button), typeof(LayoutElement), typeof(ChunkyButton));
        go.transform.SetParent(parent, false);

        var baseImg = go.GetComponent<Image>();
        baseImg.sprite = rounded;
        baseImg.type = Image.Type.Sliced;
        baseImg.color = Darken(color, 0.55f);

        var le = go.GetComponent<LayoutElement>();
        le.preferredHeight = height;
        if (width > 0) le.preferredWidth = width;

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = baseImg;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(onClick);

        // Cara
        var faceGO = new GameObject("Face", typeof(RectTransform), typeof(Image));
        faceGO.transform.SetParent(go.transform, false);
        var faceRT = faceGO.GetComponent<RectTransform>();
        faceRT.anchorMin = Vector2.zero;
        faceRT.anchorMax = Vector2.one;
        faceRT.offsetMin = new Vector2(0, depth);
        faceRT.offsetMax = Vector2.zero;
        var faceImg = faceGO.GetComponent<Image>();
        faceImg.sprite = rounded;
        faceImg.type = Image.Type.Sliced;
        faceImg.color = color;
        faceImg.raycastTarget = false;

        // Brillo superior
        var shineGO = new GameObject("Shine", typeof(RectTransform), typeof(Image));
        shineGO.transform.SetParent(faceGO.transform, false);
        var shineRT = shineGO.GetComponent<RectTransform>();
        shineRT.anchorMin = new Vector2(0, 1);
        shineRT.anchorMax = new Vector2(1, 1);
        shineRT.offsetMin = new Vector2(20, -20);
        shineRT.offsetMax = new Vector2(-20, -9);
        var shineImg = shineGO.GetComponent<Image>();
        shineImg.sprite = pill;
        shineImg.type = Image.Type.Sliced;
        shineImg.color = new Color(1f, 1f, 1f, 0.30f);
        shineImg.raycastTarget = false;

        // Texto
        var txt = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        txt.transform.SetParent(faceGO.transform, false);
        Stretch(txt.GetComponent<RectTransform>(), 0);
        var t = txt.GetComponent<TextMeshProUGUI>();
        ApplyFont(t);
        t.text = label;
        t.fontSize = fontSize;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.raycastTarget = false;
        t.outlineWidth = 0.22f;
        t.outlineColor = (Color32)outlineColor;

        var chunky = go.GetComponent<ChunkyButton>();
        chunky.face = faceRT;
        chunky.faceImage = faceImg;
        chunky.baseColor = color;
        chunky.depth = depth;

        return btn;
    }

    private TMP_InputField MakeInputField(Transform parent, string placeholder, float height)
    {
        var go = new GameObject("CodeInput", typeof(RectTransform), typeof(Image),
            typeof(TMP_InputField), typeof(LayoutElement));
        go.transform.SetParent(parent, false);

        // Borde oscuro
        var img = go.GetComponent<Image>();
        img.sprite = rounded;
        img.type = Image.Type.Sliced;
        img.color = outlineColor;
        go.GetComponent<LayoutElement>().preferredHeight = height;

        // Relleno claro
        var fillGO = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGO.transform.SetParent(go.transform, false);
        Stretch(fillGO.GetComponent<RectTransform>(), 5);
        var fill = fillGO.GetComponent<Image>();
        fill.sprite = rounded;
        fill.type = Image.Type.Sliced;
        fill.color = fieldColor;
        fill.raycastTarget = false;

        // Área de texto (con máscara)
        var area = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
        area.transform.SetParent(fillGO.transform, false);
        Stretch(area.GetComponent<RectTransform>(), 14);

        // Placeholder
        var phGO = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI));
        phGO.transform.SetParent(area.transform, false);
        Stretch(phGO.GetComponent<RectTransform>(), 0);
        var ph = phGO.GetComponent<TextMeshProUGUI>();
        ApplyFont(ph);
        ph.text = placeholder;
        ph.fontSize = 34;
        ph.fontStyle = FontStyles.Bold;
        ph.alignment = TextAlignmentOptions.Center;
        ph.color = new Color(mutedTextColor.r, mutedTextColor.g, mutedTextColor.b, 0.55f);
        ph.raycastTarget = false;

        // Texto escrito
        var tGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        tGO.transform.SetParent(area.transform, false);
        Stretch(tGO.GetComponent<RectTransform>(), 0);
        var t = tGO.GetComponent<TextMeshProUGUI>();
        ApplyFont(t);
        t.fontSize = 38;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.color = textColor;
        t.raycastTarget = false;

        var input = go.GetComponent<TMP_InputField>();
        input.transition = Selectable.Transition.None;
        input.textViewport = area.GetComponent<RectTransform>();
        input.textComponent = t;
        input.placeholder = ph;
        input.characterLimit = 8;
        input.customCaretColor = true;
        input.caretColor = primaryColor;
        input.caretWidth = 4;
        input.selectionColor = new Color(primaryColor.r, primaryColor.g, primaryColor.b, 0.35f);
        input.onValueChanged.AddListener(v =>
        {
            string up = v.ToUpper();
            if (up != v) input.SetTextWithoutNotify(up);
        });

        return input;
    }

    private static Color Darken(Color c, float f)
    {
        return new Color(c.r * f, c.g * f, c.b * f, c.a);
    }

    private static void Stretch(RectTransform rt, float padding)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padding, padding);
        rt.offsetMax = new Vector2(-padding, -padding);
    }

    // Degradado vertical sin necesidad de assets
    private static Sprite MakeGradientSprite(Color top, Color bottom)
    {
        const int h = 128;
        var tex = new Texture2D(1, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++)
            tex.SetPixel(0, y, Color.Lerp(bottom, top, y / (h - 1f)));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 1, h), new Vector2(0.5f, 0.5f), 100f);
    }

    // Sprite de rectángulo redondeado (9-slice) sin necesidad de assets
    private static Sprite MakeRoundedSprite(int size, int radius)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float cx = Mathf.Clamp(px, radius, size - radius);
                float cy = Mathf.Clamp(py, radius, size - radius);
                float d = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                float a = Mathf.Clamp01(radius - d + 0.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }

    private static void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }
}