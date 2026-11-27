using System;
using UnityEngine;

namespace SubterraneanSpire.Rooms
{
    // The way down. Closed (trigger disabled) until the room is clear; stepping in fires Entered.
    [RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
    public class Trapdoor : MonoBehaviour
    {
        [SerializeField] Sprite closedSprite;
        [SerializeField] Sprite openSprite;

        public event Action Entered;

        SpriteRenderer spriteRenderer;
        Collider2D trigger;

        void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            trigger = GetComponent<Collider2D>();
        }

        public void SetOpen(bool open)
        {
            spriteRenderer.sprite = open ? openSprite : closedSprite;
            trigger.enabled = open;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player")) Entered?.Invoke();
        }
    }
}
