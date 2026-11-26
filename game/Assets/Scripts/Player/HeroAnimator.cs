using UnityEngine;

namespace SubterraneanSpire.Player
{
    // Code-driven sprite animation (no Animator): per direction, frames = idle0, idle1, walk0..walk3.
    // Side frames face right and are flipped for left. Faces the aim while shooting, else the movement.
    [RequireComponent(typeof(SpriteRenderer), typeof(Rigidbody2D))]
    public class HeroAnimator : MonoBehaviour
    {
        [SerializeField] Sprite[] down = new Sprite[6];
        [SerializeField] Sprite[] up = new Sprite[6];
        [SerializeField] Sprite[] side = new Sprite[6];
        [SerializeField] float idleFps = 2f;
        [SerializeField] float walkFps = 8f;
        [SerializeField] float walkThreshold = 0.5f;  // tiles per second

        SpriteRenderer spriteRenderer;
        Rigidbody2D body;
        PlayerShooting shooting;
        Vector2 facing = Vector2.down;

        void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            body = GetComponent<Rigidbody2D>();
            shooting = GetComponent<PlayerShooting>();
        }

        void LateUpdate()
        {
            var velocity = body.linearVelocity;
            var moving = velocity.magnitude > walkThreshold;

            if (shooting != null && shooting.Aim != Vector2.zero) facing = shooting.Aim;
            else if (moving) facing = Mathf.Abs(velocity.x) > Mathf.Abs(velocity.y)
                ? new Vector2(Mathf.Sign(velocity.x), 0f)
                : new Vector2(0f, Mathf.Sign(velocity.y));

            var frames = facing.y > 0f ? up : facing.y < 0f ? down : side;
            var index = moving ? 2 + (int)(Time.time * walkFps) % 4 : (int)(Time.time * idleFps) % 2;
            spriteRenderer.sprite = frames[index];
            spriteRenderer.flipX = facing.x < 0f;
        }
    }
}
