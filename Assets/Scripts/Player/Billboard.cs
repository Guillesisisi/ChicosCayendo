using UnityEngine;

public class Billboard : MonoBehaviour
{
    private Camera cam;

    // LateUpdate: después de que se muevan el jugador y la cámara
    private void LateUpdate()
    {
        // Se vuelve a buscar si cambia la escena o la cámara
        if (cam == null || !cam.isActiveAndEnabled)
            cam = Camera.main;

        if (cam == null) return;

        // Misma orientación que la cámara: nunca se ve al revés
        transform.rotation = cam.transform.rotation;
    }
}