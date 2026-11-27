using UnityEngine;

namespace SubterraneanSpire.Enemies
{
    // Walks straight at the player with a little inertia; hurts on contact.
    public class Chaser : Enemy
    {
        [SerializeField] float acceleration = 12f;

        protected override void Act()
        {
            var desired = ToTarget.normalized * Speed;
            Body.linearVelocity = Vector2.MoveTowards(Body.linearVelocity, desired, acceleration * Time.fixedDeltaTime);
        }
    }
}
