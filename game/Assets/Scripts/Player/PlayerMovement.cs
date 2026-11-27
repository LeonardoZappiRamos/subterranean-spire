using SubterraneanSpire.Items;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SubterraneanSpire.Player
{
    // WASD, 8 directions with inertia. Wall sliding comes from the frictionless collider material.
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField] float maxSpeed = 5f;       // tiles per second
        [SerializeField] float acceleration = 40f;  // speed gained per second while a key is held
        [SerializeField] float deceleration = 30f;  // speed lost per second after release

        readonly LastPressedAxis horizontal = new LastPressedAxis(Key.A, Key.D);
        readonly LastPressedAxis vertical = new LastPressedAxis(Key.S, Key.W);
        Rigidbody2D body;
        Vector2 input;

        void Awake() => body = GetComponent<Rigidbody2D>();

        void Update() => input = new Vector2(horizontal.Read(), vertical.Read()).normalized; // diagonals aren't faster

        public void Apply(ItemData item) => maxSpeed += item.moveSpeed;

        void FixedUpdate()
        {
            var rate = input == Vector2.zero ? deceleration : acceleration;
            body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, input * maxSpeed, rate * Time.fixedDeltaTime);
        }
    }
}
