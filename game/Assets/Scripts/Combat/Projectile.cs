using UnityEngine;

namespace SubterraneanSpire.Combat
{
    // Trigger collider: dies on the first solid thing it touches that isn't its owner.
    [RequireComponent(typeof(Rigidbody2D))]
    public class Projectile : MonoBehaviour
    {
        public float Damage { get; private set; }

        Rigidbody2D owner;

        public void Launch(Vector2 velocity, float lifetime, float damage, Rigidbody2D owner)
        {
            GetComponent<Rigidbody2D>().linearVelocity = velocity;
            Damage = damage;
            this.owner = owner;
            Destroy(gameObject, lifetime);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.isTrigger || (owner != null && other.attachedRigidbody == owner)) return;
            // Week 2: enemies read Damage here.
            Destroy(gameObject);
        }
    }
}
