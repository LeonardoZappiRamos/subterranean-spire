using UnityEngine;

namespace SubterraneanSpire.Combat
{
    // Trigger collider: damages HealthSystems of the other team (passing through `pierce` of them)
    // and dies on anything else solid. Flies through its own team (the shooter and, for enemies,
    // other enemies).
    [RequireComponent(typeof(Rigidbody2D))]
    public class Projectile : MonoBehaviour
    {
        public float Damage { get; private set; }

        bool hostile;  // true = fired by an enemy, hurts the player
        int pierce;    // targets it can still pass through after hitting them

        public void Launch(Vector2 velocity, float lifetime, float damage, bool hostile, int pierce = 0)
        {
            GetComponent<Rigidbody2D>().linearVelocity = velocity;
            Damage = damage;
            this.hostile = hostile;
            this.pierce = pierce;
            Destroy(gameObject, lifetime);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.isTrigger) return;

            var body = other.attachedRigidbody;
            if (body != null && body.TryGetComponent(out HealthSystem target))
            {
                if (target.CompareTag("Player") != hostile) return;
                target.TakeDamage(Damage);
                if (pierce-- > 0) return;
            }
            Destroy(gameObject);
        }
    }
}
