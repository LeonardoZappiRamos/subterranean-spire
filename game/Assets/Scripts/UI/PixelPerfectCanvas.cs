using UnityEngine;
using UnityEngine.U2D;

namespace SubterraneanSpire.UI
{
    // Scales the UI with the Pixel Perfect Camera's integer zoom instead of the window size, so a
    // centred 640x360 frame (2 UI units per game pixel) always covers exactly the rendered game.
    // CanvasScaler can't do this: it measures the whole window, not the cropped camera frame.
    [RequireComponent(typeof(Canvas))]
    public class PixelPerfectCanvas : MonoBehaviour
    {
        [SerializeField] PixelPerfectCamera pixelCamera;
        [SerializeField] float unitsPerGamePixel = 2f;

        Canvas canvas;

        void Awake() => canvas = GetComponent<Canvas>();

        void Update() => canvas.scaleFactor = pixelCamera.pixelRatio / unitsPerGamePixel;
    }
}
