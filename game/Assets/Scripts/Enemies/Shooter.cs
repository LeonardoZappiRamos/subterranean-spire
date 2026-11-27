using SubterraneanSpire.Combat;
using UnityEngine;

namespace SubterraneanSpire.Enemies
{
    // Keeps its distance and fires aimed shots, swelling for `windup` seconds before each one.
    public class Shooter : Enemy
    {
        [SerializeField] Projectile projectilePrefab;
        [SerializeField] float preferredDistance = 4f;  // tiles
        [SerializeField] float fireInterval = 2f;       // seconds, divided by AttackSpeed
        [SerializeField] float windup = 0.4f;
        [SerializeField] float damage = 1f;
        [SerializeField] float projectileSpeed = 6f;
        [SerializeField] float range = 9f;
        [SerializeField] float spawnOffset = 0.6f;

        float timer;

        protected override void Awake()
        {
            base.Awake();
            timer = fireInterval;  // don't shoot the instant the room starts
        }

        protected override void Act()
        {
            var toTarget = ToTarget;
            var distance = toTarget.magnitude;
            var direction = distance > 0f ? toTarget / distance : Vector2.down;

            var move = distance > preferredDistance + 0.5f ? direction
                : distance < preferredDistance - 0.5f ? -direction
                : Vector2.zero;
            Body.linearVelocity = move * Speed;

            timer -= Time.fixedDeltaTime;
            Telegraph(1f - timer / windup);
            if (timer > 0f) return;

            timer = fireInterval / AttackSpeed;
            Telegraph(0f);
            // ponytail: Instantiate/Destroy per shot, same as the player; pool together if needed.
            var projectile = Instantiate(projectilePrefab, Body.position + direction * spawnOffset, Quaternion.identity);
            projectile.Launch(direction * projectileSpeed, range / projectileSpeed, damage, hostile: true);
        }
    }
}
