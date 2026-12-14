using Lunina.Audio;
using Lunina.Core;
using Lunina.Vfx;
using UnityEngine;

namespace Lunina.Missions
{
    /// <summary>
    /// Per-scene objective: collect a total value of items (loot quota in the bank, the key in the
    /// dungeon). Reports progress to the HUD; exits query <see cref="IsComplete"/>.
    /// </summary>
    public sealed class ObjectiveTracker : MonoBehaviour
    {
        [SerializeField] private string label = "Добыча";
        [SerializeField, Min(0)] private int required = 6;
        [SerializeField] private string completeLabel = "Беги к выходу";

        public int Collected { get; private set; }
        public bool IsComplete => Collected >= required;

        public void Configure(string newLabel, int newRequired, string newCompleteLabel)
        {
            label = newLabel;
            required = newRequired;
            completeLabel = newCompleteLabel;
        }

        private void OnEnable() => EventBus.Subscribe<CollectibleCollectedEvent>(OnCollected);
        private void OnDisable() => EventBus.Unsubscribe<CollectibleCollectedEvent>(OnCollected);
        private void Start() => Report();

        private void OnCollected(CollectibleCollectedEvent e)
        {
            var wasComplete = IsComplete;
            Collected += e.Value;
            Report();
            if (wasComplete || !IsComplete) return;

            AudioService.Instance?.Play(Sfx.ObjectiveComplete);
            if (PlayerLocator.Current != null) VfxService.Play(VfxKind.Confetti, PlayerLocator.Current.position);
        }

        private void Report()
        {
            var evt = IsComplete
                ? new ObjectiveProgressEvent { Label = completeLabel }
                : new ObjectiveProgressEvent { Label = label, Current = Collected, Required = required };
            EventBus.Publish(evt);
        }
    }
}
