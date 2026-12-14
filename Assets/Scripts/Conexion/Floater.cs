using UnityEngine;

// ------------------------------------------------------------
// Formas del fondo que flotan hacia arriba
// ------------------------------------------------------------
public class Floater : MonoBehaviour
{
    public RectTransform area;
    public float speed = 30f;
    public float spin = 10f;
    public float phase;

    private RectTransform rt;

    private void Awake()
    {
        rt = (RectTransform)transform;
    }

    private void Update()
    {
        if (area == null) return;
        float dt = Time.unscaledDeltaTime;

        Vector2 p = rt.anchoredPosition;
        p.y += speed * dt;
        p.x += Mathf.Sin(Time.unscaledTime * 0.5f + phase) * 12f * dt;

        float halfH = area.rect.height * 0.5f + 160f;
        if (p.y > halfH)
        {
            p.y = -halfH;
            p.x = Random.Range(-area.rect.width * 0.5f, area.rect.width * 0.5f);
        }

        rt.anchoredPosition = p;
        rt.Rotate(0f, 0f, spin * dt);
    }
}