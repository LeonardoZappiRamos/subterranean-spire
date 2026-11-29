using UnityEngine;

namespace SubterraneanSpire.Feel
{
    // Jitters the camera around its rest position, snapped to whole pixels so the art stays crisp.
    // A stronger shake replaces a weaker one; weaker ones don't cut a big shake short.
    public class CameraShake : MonoBehaviour
    {
        [SerializeField] float pixelsPerUnit = 16f;

        Vector3 rest;
        float strength;   // tiles
        float duration;
        float remaining;

        void Awake() => rest = transform.position;

        public void Shake(float tiles, float seconds)
        {
            if (remaining > 0f && strength * remaining / duration > tiles) return;  // current shake still stronger
            strength = tiles;
            duration = remaining = seconds;
        }

        void LateUpdate()
        {
            if (remaining <= 0f)
            {
                transform.position = rest;
                return;
            }
            remaining -= Time.unscaledDeltaTime;  // still settles if the game pauses mid-shake
            var offset = Random.insideUnitCircle * strength * Mathf.Clamp01(remaining / duration);
            offset = new Vector2(Mathf.Round(offset.x * pixelsPerUnit), Mathf.Round(offset.y * pixelsPerUnit)) / pixelsPerUnit;
            transform.position = rest + (Vector3)offset;
        }
    }
}
