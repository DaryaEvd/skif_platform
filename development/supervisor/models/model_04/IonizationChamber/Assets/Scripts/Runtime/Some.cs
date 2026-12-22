using UnityEngine;

public class UiBuildDebug : MonoBehaviour
{
    [SerializeField] private Canvas canvas;
    [SerializeField] private RectTransform rootRect;

    // Logs a few UI sizing values for quick build diagnostics.
    void Start()
    {
        Debug.Log($"Screen: {Screen.width}x{Screen.height}, fullscreen={Screen.fullScreen}, mode={Screen.fullScreenMode}");
        
        if (canvas != null)
            Debug.Log($"Canvas scaleFactor={canvas.scaleFactor}, pixelRect={canvas.pixelRect}");

        if (rootRect != null)
            Debug.Log($"Root rect size: {rootRect.rect.width}x{rootRect.rect.height}");
    }
}
