using SubterraneanSpire.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SubterraneanSpire.Player
{
    // Arrow keys, 4 cardinal directions; the most recently pressed arrow wins.
    // Projectile inherits part of the player's velocity.
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerShooting : MonoBehaviour
    {
        [SerializeField] Projectile projectilePrefab;
        [SerializeField] float fireRate = 3f;          // shots per second
        [SerializeField] float damage = 1f;
        [SerializeField] float range = 6f;             // tiles
        [SerializeField] float projectileSpeed = 10f;  // tiles per second
        [SerializeField, Range(0f, 1f)] float inheritVelocity = 0.5f;
        [SerializeField] float spawnOffset = 0.5f;

        readonly LastPressedAxis horizontal = new LastPressedAxis(Key.LeftArrow, Key.RightArrow);
        readonly LastPressedAxis vertical = new LastPressedAxis(Key.DownArrow, Key.UpArrow);
        Rigidbody2D body;
        float nextShotTime;

        // Cardinal direction the arrows are held toward this frame, zero when none.
        public Vector2 Aim { get; private set; }

        void Awake() => body = GetComponent<Rigidbody2D>();

        void Update()
        {
            var dir = Aim = AimDirection();
            if (dir == Vector2.zero || Time.time < nextShotTime) return;

            nextShotTime = Time.time + 1f / fireRate;
            // ponytail: Instantiate/Destroy per shot; pool if the profiler shows GC spikes on WebGL.
            var projectile = Instantiate(projectilePrefab, (Vector2)transform.position + dir * spawnOffset, Quaternion.identity);
            projectile.Launch(dir * projectileSpeed + body.linearVelocity * inheritVelocity, range / projectileSpeed, damage, hostile: false);
        }

        Vector2 AimDirection()
        {
            var x = horizontal.Read();
            var y = vertical.Read();
            if (x != 0 && (y == 0 || horizontal.LastPressTime >= vertical.LastPressTime)) return new Vector2(x, 0f);
            if (y != 0) return new Vector2(0f, y);
            return Vector2.zero;
        }
    }
}
