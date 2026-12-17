using UnityEngine;

namespace Lunina.Player
{
    public sealed class SprintStamina
    {
        public const float Speed = 4.2f;
        private const float Duration = 4f, Recharge = 5f, Delay = .8f;
        private float _delay;
        public float Fraction { get; private set; } = 1f;
        public bool Exhausted { get; private set; }

        public bool Tick(bool running, float dt)
        {
            if (dt <= 0) return false;
            if (running && !Exhausted)
            {
                Fraction = Mathf.Max(0, Fraction - dt / Duration);
                _delay = Delay;
                Exhausted = Fraction <= 0;
                return true;
            }
            float rechargeTime = Mathf.Max(0, dt - _delay);
            _delay = Mathf.Max(0, _delay - dt);
            Fraction = Mathf.Min(1, Fraction + rechargeTime / Recharge);
            // Holding Shift after exhaustion must not produce tiny intermittent sprints.
            if (Fraction >= .4f) Exhausted = false;
            return false;
        }
    }
}
