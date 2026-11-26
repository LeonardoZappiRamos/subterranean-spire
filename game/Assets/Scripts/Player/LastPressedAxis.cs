using UnityEngine;
using UnityEngine.InputSystem;

namespace SubterraneanSpire.Player
{
    // One keyboard axis where opposite keys don't cancel: the most recently pressed one wins
    // (hold W, tap S -> down; release S -> back to up).
    public class LastPressedAxis
    {
        readonly Key negative, positive;
        int lastDirection;

        public LastPressedAxis(Key negative, Key positive)
        {
            this.negative = negative;
            this.positive = positive;
        }

        // Time of the last key-down on this axis; lets callers pick between two axes.
        public float LastPressTime { get; private set; } = float.NegativeInfinity;

        // Call once per frame from Update (relies on wasPressedThisFrame).
        public int Read()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return 0;

            var neg = keyboard[negative];
            var pos = keyboard[positive];
            if (pos.wasPressedThisFrame) { lastDirection = 1; LastPressTime = Time.time; }
            if (neg.wasPressedThisFrame) { lastDirection = -1; LastPressTime = Time.time; }

            if (pos.isPressed && neg.isPressed) return lastDirection;
            return pos.isPressed ? 1 : neg.isPressed ? -1 : 0;
        }
    }
}
