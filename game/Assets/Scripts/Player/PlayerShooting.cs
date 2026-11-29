using System;
using SubterraneanSpire.Combat;
using SubterraneanSpire.Items;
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
        [SerializeField] int extraProjectiles;         // raised by items
        [SerializeField] float spreadAngle = 10f;      // degrees between shots of one volley
        [SerializeField] int pierce;                   // raised by items

        readonly LastPressedAxis horizontal = new LastPressedAxis(Key.LeftArrow, Key.RightArrow);
        readonly LastPressedAxis vertical = new LastPressedAxis(Key.DownArrow, Key.UpArrow);
        Rigidbody2D body;
        float nextShotTime;

        // Cardinal direction the arrows are held toward this frame, zero when none.
        public Vector2 Aim { get; private set; }

        public event Action Fired;  // once per volley

        void Awake() => body = GetComponent<Rigidbody2D>();

        void Update()
        {
            var dir = Aim = AimDirection();
            if (dir == Vector2.zero || Time.time < nextShotTime) return;

            nextShotTime = Time.time + 1f / fireRate;
            Fired?.Invoke();
            for (var i = 0; i <= extraProjectiles; i++)
            {
                // Fan centred on the aim: 2 shots at ±spread/2, 3 at -spread/0/+spread, ...
                var shotDir = (Vector2)(Quaternion.Euler(0f, 0f, (i - extraProjectiles / 2f) * spreadAngle) * dir);
                // ponytail: Instantiate/Destroy per shot; pool if the profiler shows GC spikes on WebGL.
                var projectile = Instantiate(projectilePrefab, (Vector2)transform.position + shotDir * spawnOffset, Quaternion.identity);
                projectile.Launch(shotDir * projectileSpeed + body.linearVelocity * inheritVelocity, range / projectileSpeed, damage,
                    hostile: false, pierce);
            }
        }

        public void Apply(ItemData item)
        {
            damage += item.damage;
            fireRate += item.fireRate;
            range += item.range;
            extraProjectiles += item.extraProjectiles;
            pierce += item.pierce;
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
