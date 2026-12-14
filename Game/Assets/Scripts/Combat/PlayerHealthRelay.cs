using System.Collections;
using Lunina.Audio;
using Lunina.Vfx;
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

        private Vector2? _checkpoint;
        private bool _readReceipt;
        public bool HasCheckpoint => _checkpoint.HasValue;

        public void SaveCheckpoint(Vector2 location)
        {
            if (HasCheckpoint || gameObject.scene.name != SceneNames.Stairs) return;
            _checkpoint = location;
            Lunina.Core.States.MissionState.Note("beat_anchor");
            AudioService.PlayCue(Sfx.Checkpoint);
            VfxService.Popup("ТОЧКА ВОЗВРАТА", location + Vector2.up, Color.cyan, .85f);
        }

        private void OnDied()
        {
            if (_checkpoint.HasValue) StartCoroutine(Respawn(_checkpoint.Value));
            else EventBus.Publish(new PlayerDefeatedEvent { Cause = defeatCause });
        }

        private IEnumerator Respawn(Vector2 position)
        {
            // Wait for the hazard to finish applying knockback. No reload: collected coins stay collected.
            yield return new WaitForFixedUpdate();
            var body = GetComponent<Rigidbody2D>();
            body.position = position;
            body.transform.position = position; // Sync the interpolated visual pose before notifying the HUD.
            body.velocity = Vector2.zero;
            _health.Revive();
            if (!_readReceipt)
            {
                _readReceipt = true;
                Lunina.Core.States.MissionState.Note("beat_return");
            }
            AudioService.PlayCue(Sfx.Whoosh);
            VfxService.Play(VfxKind.Unlock, position);
            VfxService.Popup("СВЯЗЬ ВОССТАНОВЛЕНА", position, Color.cyan, .85f);
        }
    }
}
