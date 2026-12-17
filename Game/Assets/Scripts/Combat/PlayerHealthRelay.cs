using Lunina.Audio;
using Lunina.Core;
using UnityEngine;

namespace Lunina.Combat
{
    /// <summary>Bridges the player's Health to game rules and HUD: reports HP and publishes defeat on death.</summary>
    [RequireComponent(typeof(Health))]
    public sealed class PlayerHealthRelay : MonoBehaviour
    {
        [SerializeField] private string defeatCause = "Ты пал.";

        private Health _health;

        private void Awake() => _health = GetComponent<Health>();

        private void OnEnable()
        {
            _health.Changed += OnChanged;
            _health.Died += OnDied;
        }

        private void OnDisable()
        {
            _health.Changed -= OnChanged;
            _health.Died -= OnDied;
        }

        private int _last = int.MaxValue;

        private void OnChanged(int current, int max)
        {
            if (current < _last && _last != int.MaxValue && current > 0) AudioService.Instance?.Play(Sfx.PlayerHurt);
            _last = current;
            EventBus.Publish(new PlayerHealthChangedEvent { Current = current, Max = max });
        }

        private void OnDied() => EventBus.Publish(new PlayerDefeatedEvent { Cause = defeatCause });
    }
}
