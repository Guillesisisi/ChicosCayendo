using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ------------------------------------------------------------
// Botón con relieve: hover = crece, click = se hunde
// ------------------------------------------------------------
public class ChunkyButton : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public RectTransform face;
    public Image faceImage;
    public Color baseColor = Color.white;
    public float depth = 10f;

    private Button btn;
    private bool hover, down;
    private float press, scale = 1f;

    private void Awake()
    {
        btn = GetComponent<Button>();
    }

    private void OnDisable()
    {
        hover = down = false;
        press = 0f;
        scale = 1f;
        transform.localScale = Vector3.one;
    }

    private void Update()
    {
        if (face == null) return;

        bool on = btn == null || btn.interactable;
        float targetPress = (on && down) ? 1f : 0f;
        float targetScale = !on ? 1f : down ? 0.97f : hover ? 1.06f : 1f;

        float k = 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime);
        press = Mathf.Lerp(press, targetPress, k);
        scale = Mathf.Lerp(scale, targetScale, k);

        float d = depth * 0.7f * press;
        face.offsetMin = new Vector2(0f, depth - d);
        face.offsetMax = new Vector2(0f, -d);
        transform.localScale = Vector3.one * scale;

        faceImage.color = on ? baseColor : Color.Lerp(baseColor, Color.gray, 0.7f);
    }

    public void OnPointerEnter(PointerEventData e) { hover = true; }
    public void OnPointerExit(PointerEventData e) { hover = false; down = false; }
    public void OnPointerDown(PointerEventData e) { down = true; }
    public void OnPointerUp(PointerEventData e) { down = false; }
}