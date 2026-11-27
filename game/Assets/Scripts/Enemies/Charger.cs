using UnityEngine;

namespace SubterraneanSpire.Enemies
{
    // Creeps closer, then squashes (aim locked at the start of the windup, so it can be
    // sidestepped), dashes in a straight line until it hits something or runs out, and rests.
    public class Charger : Enemy
    {
        enum State { Approach, Windup, Charge, Recover }

        [SerializeField] float triggerRange = 5f;      // tiles
        [SerializeField] float windup = 0.6f;          // seconds
        [SerializeField] float chargeSpeedMultiplier = 5f;
        [SerializeField] float chargeDuration = 0.6f;
        [SerializeField] float recover = 1f;           // seconds, divided by AttackSpeed

        State state;
        float timer;
        Vector2 chargeDirection;

        protected override void Act()
        {
            timer -= Time.fixedDeltaTime;
            switch (state)
            {
                case State.Approach:
                    Body.linearVelocity = ToTarget.normalized * Speed;
                    if (ToTarget.magnitude < triggerRange)
                    {
                        chargeDirection = ToTarget.normalized;
                        Enter(State.Windup, windup);
                    }
                    break;
                case State.Windup:
                    Body.linearVelocity = Vector2.zero;
                    Telegraph(1f - timer / windup);
                    if (timer <= 0f)
                    {
                        Telegraph(0f);
                        Enter(State.Charge, chargeDuration);
                    }
                    break;
                case State.Charge:
                    Body.linearVelocity = chargeDirection * Speed * chargeSpeedMultiplier;
                    if (timer <= 0f) Enter(State.Recover, recover / AttackSpeed);
                    break;
                case State.Recover:
                    Body.linearVelocity = Vector2.zero;
                    if (timer <= 0f) Enter(State.Approach, 0f);
                    break;
            }
        }

        void Enter(State next, float duration)
        {
            state = next;
            timer = duration;
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            if (state == State.Charge) Enter(State.Recover, recover / AttackSpeed);
        }
    }
}
