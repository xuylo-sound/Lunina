using Lunina.Audio;
using Lunina.Core;
using Lunina.Dialogue;
using UnityEngine;

namespace Lunina.Missions
{
    /// <summary>
    /// Trigger volume at the end of a mission. When the player enters and the scene's objective is
    /// complete, publishes <see cref="MissionCompletedEvent"/>; the active GameState decides what that
    /// means (for the heist: an abrupt cut to black and waking up in the dungeon).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class MissionExitTrigger : MonoBehaviour
    {
        [SerializeField] private MissionId mission = MissionId.BankHeist;
        [Tooltip("Optional. If set, the exit only works once this objective is complete.")]
        [SerializeField] private ObjectiveTracker objective;
        [SerializeField] private string lockedMessage = "Рано. Дело ещё не сделано.";
        [Tooltip("Played when the exit is taken (the van door). StartLevel = none.")]
        [SerializeField] private Sfx exitSound = Sfx.StartLevel;
        [SerializeField] private bool hasExitSound;

        private bool _fired;
        private float _nextMessageTime;

        public void Configure(MissionId newMission, ObjectiveTracker tracker, string locked)
        {
            mission = newMission;
            objective = tracker;
            lockedMessage = locked;
        }

        public void ConfigureExitSound(Sfx sound)
        {
            exitSound = sound;
            hasExitSound = true;
        }

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_fired || PlayerLocator.Current == null || other.transform != PlayerLocator.Current) return;

            if (objective != null && !objective.IsComplete)
            {
                if (Time.time >= _nextMessageTime)
                {
                    _nextMessageTime = Time.time + 3f;
                    DialogueSystem.Say(new DialogueLine("", lockedMessage, 2f), priority: 3);
                    AudioService.Instance?.Play(Sfx.Locked);
                    Vfx.VfxService.Popup("ЗАПЕРТО", PlayerLocator.Current.position, new Color(0.9f, 0.3f, 0.3f));
                }
                return;
            }

            _fired = true;
            if (hasExitSound) AudioService.Instance?.Play(exitSound);
            EventBus.Publish(new MissionCompletedEvent { Mission = mission });
        }
    }
}
