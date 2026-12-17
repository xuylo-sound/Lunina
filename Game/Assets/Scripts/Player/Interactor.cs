using Lunina.Core;
using UnityEngine;

namespace Lunina.Player
{
    /// <summary>
    /// Finds the nearest <see cref="IInteractable"/> in range, shows its prompt on the HUD and
    /// handles press or hold interaction. Interactables need a (trigger) Collider2D to be found.
    /// </summary>
    [RequireComponent(typeof(InputReader))]
    public sealed class Interactor : MonoBehaviour
    {
        [SerializeField] private float radius = 1.1f;
        [SerializeField] private LayerMask mask = ~0;

        private readonly Collider2D[] _hits = new Collider2D[16];
        private InputReader _input;
        private IInteractable _current;
        private float _holdTime;
        private string _lastPrompt;
        private string _action;
        private string _pressHint;
        private string _holdHint;
        private float _lastProgress = -1f;

        private void Awake() => _input = GetComponent<InputReader>();

        private void OnDisable() => SetPrompt(null, -1f);

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            var nearest = FindNearest();
            if (nearest != _current || (nearest != null && _action != nearest.Prompt))
            {
                CancelHold();
                _current = nearest;
                if (nearest != null)
                {
                    _action = nearest.Prompt;
                    _pressHint = $"[E / Y] {nearest.Prompt}";
                    _holdHint = $"[Удерживай E / Y] {nearest.Prompt}";
                }
            }

            if (_current == null)
            {
                SetPrompt(null, -1f);
                return;
            }

            if (_current is IHoldInteractable hold)
            {
                if (_input.InteractHeld)
                {
                    _holdTime += Time.deltaTime;
                    var progress = Mathf.Clamp01(_holdTime / Mathf.Max(0.01f, hold.HoldSeconds));
                    hold.OnHoldProgress(this, progress);
                    if (progress >= 1f)
                    {
                        hold.Interact(this);
                        _holdTime = 0f;
                    }
                    SetPrompt(_pressHint, progress);
                }
                else
                {
                    CancelHold();
                    SetPrompt(_holdHint, -1f);
                }
                return;
            }

            SetPrompt(_pressHint, -1f);
            if (_input.InteractPressed) _current.Interact(this);
        }

        private IInteractable FindNearest()
        {
            var count = Physics2D.OverlapCircleNonAlloc(transform.position, radius, _hits, mask);
            IInteractable best = null;
            var bestDistance = float.MaxValue;

            for (var i = 0; i < count; i++)
            {
                var candidate = _hits[i].GetComponentInParent<IInteractable>();
                if (candidate == null || !candidate.CanInteract(this)) continue;
                if (gameObject.scene.name == SceneNames.Dungeon &&
                    Physics2D.Linecast(transform.position, _hits[i].transform.position, 1 << 8)) continue;

                var d = ((Vector2)_hits[i].bounds.ClosestPoint(transform.position) - (Vector2)transform.position).sqrMagnitude;
                if (d >= bestDistance) continue;
                bestDistance = d;
                best = candidate;
            }

            return best;
        }

        private void CancelHold()
        {
            if (_holdTime > 0f && _current is IHoldInteractable hold) hold.OnHoldCancelled(this);
            _holdTime = 0f;
        }

        // Only publish when something changed, to keep the bus quiet.
        private void SetPrompt(string text, float progress)
        {
            if (text == _lastPrompt && Mathf.Approximately(progress, _lastProgress)) return;
            _lastPrompt = text;
            _lastProgress = progress;
            EventBus.Publish(new InteractionPromptEvent { Text = text, Progress = progress });
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
