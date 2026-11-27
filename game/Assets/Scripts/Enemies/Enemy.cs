using System;
using SubterraneanSpire.Combat;
using UnityEngine;

namespace SubterraneanSpire.Enemies
{
    // Shared enemy plumbing: stats from EnemyData, player lookup, contact damage, death,
    // 2-frame bob animation and a squash telegraph. Subclasses only implement Act().
    [RequireComponent(typeof(Rigidbody2D), typeof(HealthSystem), typeof(SpriteRenderer))]
    public abstract class Enemy : MonoBehaviour
    {
        public static event Action<Enemy> Killed;

        [SerializeField] EnemyData data;  // used when placed by hand; spawners call Setup instead
        [SerializeField] Sprite[] frames;
        [SerializeField] float fps = 4f;

        public EnemyData Data => data;

        protected Rigidbody2D Body { get; private set; }
        protected HealthSystem Health { get; private set; }
        protected Transform Target { get; private set; }
        protected float Speed { get; private set; }
        protected float AttackSpeed { get; private set; } = 1f;
        protected Vector2 ToTarget => (Vector2)Target.position - Body.position;

        SpriteRenderer spriteRenderer;
        Vector3 baseScale = Vector3.one;
        float animationOffset;
        bool isSetUp;

        protected virtual void Awake()
        {
            Body = GetComponent<Rigidbody2D>();
            Health = GetComponent<HealthSystem>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animationOffset = UnityEngine.Random.value * 10f;  // desync the bob between enemies
            Health.Died += () =>
            {
                Killed?.Invoke(this);
                Destroy(gameObject);
            };
        }

        void Start()
        {
            if (!isSetUp) Setup(data, 1f, 1f);
            var player = GameObject.FindWithTag("Player");
            Target = player != null ? player.transform : null;
        }

        // Call right after Instantiate, before the first frame.
        public void Setup(EnemyData enemyData, float healthMultiplier, float speedMultiplier)
        {
            data = enemyData;
            isSetUp = true;
            Health.SetMax(data.maxHealth * healthMultiplier);
            Speed = data.moveSpeed * speedMultiplier;
            AttackSpeed = data.attackSpeed;
            spriteRenderer.color = data.tint;
            transform.localScale = baseScale = Vector3.one * data.scale;
        }

        void Update()
        {
            if (frames.Length > 0)
                spriteRenderer.sprite = frames[(int)((Time.time + animationOffset) * fps) % frames.Length];
        }

        void FixedUpdate()
        {
            if (Target == null || !Target.gameObject.activeInHierarchy)
            {
                Body.linearVelocity = Vector2.zero;
                return;
            }
            Act();
        }

        protected abstract void Act();

        // 0 = rest, 1 = fully squashed: a readable "about to attack" cue.
        protected void Telegraph(float amount)
        {
            amount = Mathf.Clamp01(amount) * 0.3f;
            transform.localScale = Vector3.Scale(baseScale, new Vector3(1f + amount, 1f - amount, 1f));
        }

        void OnCollisionStay2D(Collision2D collision)
        {
            var other = collision.rigidbody;
            if (other != null && other.CompareTag("Player") && other.TryGetComponent(out HealthSystem player))
                player.TakeDamage(data.contactDamage);
        }
    }
}
