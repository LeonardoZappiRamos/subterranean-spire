using System;
using UnityEngine;

namespace SubterraneanSpire.Combat
{
    // Health + shield (shield absorbs damage first). After a hit, ignores damage for
    // `invulnerability` seconds and blinks the sprite. On death the object is deactivated;
    // listeners of Died decide what happens next.
    public class HealthSystem : MonoBehaviour
    {
        [SerializeField] float maxHealth = 3f;
        [SerializeField] float invulnerability;   // seconds of i-frames after a hit, 0 = none
        [SerializeField] float blinkRate = 15f;   // toggles per second while invulnerable

        public float Max => maxHealth;
        public float Current { get; private set; }
        public float Shield { get; private set; }
        public bool IsDead => Current <= 0f;

        public event Action Changed;
        public event Action<float> Damaged;
        public event Action Died;

        SpriteRenderer spriteRenderer;
        float invulnerableUntil;

        void Awake()
        {
            Current = maxHealth;
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        void Update()
        {
            if (spriteRenderer == null || invulnerability <= 0f) return;
            spriteRenderer.enabled = Time.time >= invulnerableUntil || (int)(Time.time * blinkRate) % 2 == 0;
        }

        // Sets max health and refills (enemy floor scaling).
        public void SetMax(float max)
        {
            maxHealth = Current = max;
            Changed?.Invoke();
        }

        // False when the hit was ignored (dead or invulnerable).
        public bool TakeDamage(float amount)
        {
            if (IsDead || Time.time < invulnerableUntil) return false;

            var absorbed = Mathf.Min(Shield, amount);
            Shield -= absorbed;
            Current = Mathf.Max(0f, Current - (amount - absorbed));
            invulnerableUntil = Time.time + invulnerability;

            Damaged?.Invoke(amount);
            Changed?.Invoke();
            if (IsDead)
            {
                Died?.Invoke();
                gameObject.SetActive(false);
            }
            return true;
        }

        // Raises max health and fills the added amount (item pickup).
        public void AddMax(float amount)
        {
            maxHealth += amount;
            Current += amount;
            Changed?.Invoke();
        }

        public void Heal(float amount)
        {
            Current = Mathf.Min(maxHealth, Current + amount);
            Changed?.Invoke();
        }

        public void AddShield(float amount)
        {
            Shield += amount;
            Changed?.Invoke();
        }
    }
}
