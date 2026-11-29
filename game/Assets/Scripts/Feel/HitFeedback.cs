using System.Collections;
using SubterraneanSpire.Combat;
using UnityEngine;

namespace SubterraneanSpire.Feel
{
    // Game feel for anything with a HealthSystem: white flash + sparks + sound + optional shake on a hit,
    // a coloured burst + sound + shake on death.
    [RequireComponent(typeof(HealthSystem), typeof(SpriteRenderer))]
    public class HitFeedback : MonoBehaviour
    {
        [SerializeField] Material flashMaterial;      // draws the sprite as a solid silhouette
        [SerializeField] float flashSeconds = 0.08f;
        [SerializeField] ParticleSystem hitParticles;
        [SerializeField] ParticleSystem deathParticles;
        [SerializeField] Color deathColor = Color.white;
        [SerializeField] float hitShake;              // tiles, 0 = none
        [SerializeField] float deathShake = 0.12f;
        [SerializeField] float shakeSeconds = 0.2f;
        [SerializeField] AudioClip hitSound;
        [SerializeField] AudioClip deathSound;

        SpriteRenderer spriteRenderer;
        Material normalMaterial;
        CameraShake shake;
        GameAudio gameAudio;

        void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            normalMaterial = spriteRenderer.sharedMaterial;
            var health = GetComponent<HealthSystem>();
            health.Damaged += _ => OnHit();
            health.Died += OnDeath;
        }

        void Start()
        {
            var cam = Camera.main;
            if (cam == null) return;
            shake = cam.GetComponent<CameraShake>();
            gameAudio = cam.GetComponent<GameAudio>();
        }

        void OnHit()
        {
            Spawn(hitParticles, Color.white);
            if (gameAudio != null) gameAudio.Play(hitSound);
            if (hitShake > 0f && shake != null) shake.Shake(hitShake, shakeSeconds);
            StopAllCoroutines();
            StartCoroutine(Flash());
        }

        void OnDeath()
        {
            Spawn(deathParticles, deathColor);
            if (gameAudio != null) gameAudio.Play(deathSound);
            if (shake != null) shake.Shake(deathShake, shakeSeconds);
        }

        IEnumerator Flash()
        {
            spriteRenderer.sharedMaterial = flashMaterial;
            yield return new WaitForSeconds(flashSeconds);
            spriteRenderer.sharedMaterial = normalMaterial;
        }

        void Spawn(ParticleSystem prefab, Color color)
        {
            if (prefab == null) return;
            // ponytail: Instantiate per effect, destroyed by the system's stop action; pool if GC shows up on WebGL.
            var particles = Instantiate(prefab, transform.position, Quaternion.identity);
            var main = particles.main;
            main.startColor = color;
            particles.Play();  // prefabs don't play on awake, so the colour is set before the burst
        }
    }
}
