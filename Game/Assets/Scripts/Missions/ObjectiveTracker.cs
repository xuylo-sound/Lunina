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
            if (gameObject.scene.name == SceneNames.Alleys && Collected == 2)
                Lunina.Core.States.MissionState.Note("beat_bag");
            if (gameObject.scene.name == SceneNames.Dungeon && !wasComplete && IsComplete)
                Lunina.Core.States.MissionState.Note("beat_key");
            if (gameObject.scene.name == SceneNames.Stairs && GameManager.Instance != null)
            {
                GameManager.Instance.StairCoins = Collected;
                if (Collected == 5)
                {
                    var gm = GameManager.Instance;
                    var lines = gm.GetNarrative("beat_connected");
                    if (lines.Count > 0)
                    {
                        gm.Dialogue.Clear();
                        var voice = Resources.Load<AudioClip>("Audio/CellVoice");
                        lines[0].Voice = voice;
                        if (voice != null) lines[0].Duration = voice.length + .25f;
                        gm.Dialogue.PlaySequence(lines);
                    }
                    AudioService.Instance?.PlayLineSignal(true);
                    if (PlayerLocator.Current != null)
                        VfxService.Popup("ОБЩАЯ ЛИНИЯ", PlayerLocator.Current.position, Color.cyan);
                }
            }
            Report();
            if (wasComplete || !IsComplete) return;

            AudioService.Instance?.Play(Sfx.ObjectiveComplete);
            if (PlayerLocator.Current != null) VfxService.Play(VfxKind.Confetti, PlayerLocator.Current.position);
        }

        private void Report()
        {
            if (gameObject.scene.name == SceneNames.Stairs)
                completeLabel = "Общая линия 5/5  •  К двери";
            var evt = IsComplete
                ? new ObjectiveProgressEvent { Label = completeLabel }
                : new ObjectiveProgressEvent { Label = label, Current = Collected, Required = required };
            EventBus.Publish(evt);
        }
    }
}
