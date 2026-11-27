using UnityEngine;

namespace SubterraneanSpire.Combat
{
    // Trigger collider: damages the first HealthSystem of the other team it touches and dies on
    // anything solid. Flies through its own team (the shooter and, for enemies, other enemies).
    [RequireComponent(typeof(Rigidbody2D))]
    public class Projectile : MonoBehaviour
    {
        public float Damage { get; private set; }

        bool hostile;  // true = fired by an enemy, hurts the player

        public void Launch(Vector2 velocity, float lifetime, float damage, bool hostile)
        {
            GetComponent<Rigidbody2D>().linearVelocity = velocity;
            Damage = damage;
            this.hostile = hostile;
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
            }
            Destroy(gameObject);
        }
    }
}
