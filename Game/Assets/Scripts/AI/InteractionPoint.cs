using System.Collections;
using Lunina.Core;
using Lunina.Dialogue;
using Lunina.Utils;
using UnityEngine;

namespace Lunina.AI
{
    /// <summary>
    /// A spot in the level the antagonist can "use" while idle: rattling a cell door, whispering into
    /// a grate, tapping on glass. Gives the dungeon life when the player is hidden and telegraphs where
    /// the NPC is through sound and camera shake.
    /// </summary>
    public sealed class InteractionPoint : MonoBehaviour
    {
        [SerializeField] private float duration = 3f;
        [Tooltip("Dialogue context the NPC's DialogueTrigger plays, e.g. 'interact_cell'.")]
        [SerializeField] private string dialogueContext = "interact";
        [Tooltip("Object shaken during the interaction (e.g. the cell door). Optional.")]
        [SerializeField] private Transform rattleTarget;
        [SerializeField] private float rattleAmplitude = 0.08f;
        [SerializeField] private float shakeCamera = 0.05f;
        [SerializeField] private Vector2 lookDirection = Vector2.up;

        private Coroutine _effect;

        public Vector2 StandPosition => transform.position;
        public Vector2 LookDirection => lookDirection;

        public void Configure(string context, Transform rattle, Vector2 look)
        {
            dialogueContext = context;
            rattleTarget = rattle;
            lookDirection = look;
        }

        /// <summary>Starts the effect. Returns how long the NPC should stay busy.</summary>
        public float Perform(EnemyAI ai)
        {
            var trigger = ai.GetComponent<DialogueTrigger>();
            if (trigger != null) trigger.TryPlay(dialogueContext);

            if (rattleTarget != null)
            {
                Cancel();
                _effect = StartCoroutine(Rattle());
            }
            return duration;
        }

        public void Cancel()
        {
            if (_effect != null) StopCoroutine(_effect);
            _effect = null;
        }

        private IEnumerator Rattle()
        {
            // Bursts of shaking, like someone yanking the bars.
            var end = Time.time + duration;
            while (Time.time < end)
            {
                if (shakeCamera > 0f) EventBus.Publish(new CameraShakeEvent { Amplitude = shakeCamera, Duration = 0.25f });
                yield return rattleTarget.Shake(rattleAmplitude, 0.35f);
                yield return new WaitForSeconds(Random.Range(0.2f, 0.6f));
            }
            _effect = null;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.8f, 0.2f, 0.8f, 0.8f);
            Gizmos.DrawWireCube(transform.position, Vector3.one * 0.4f);
            Gizmos.DrawLine(transform.position, transform.position + (Vector3)lookDirection.normalized * 0.8f);
        }
    }
}
