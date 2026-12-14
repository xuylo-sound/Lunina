using Lunina.Core;
using UnityEngine;

namespace Lunina.Missions
{
    /// <summary>
    /// Shallow water in the alleys. While the player stands in one, <see cref="Audio.FootstepAudio"/>
    /// swaps the step for a splash (with spray), and every step is a noise guards can hear.
    /// Walking around puddles is the quiet route. Needs a trigger Collider2D.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class Puddle : MonoBehaviour
    {
        [SerializeField] private float noiseRadius = 4.5f;

        private static int _playerInside;

        /// <summary>True while the player overlaps any puddle.</summary>
        public static bool PlayerInside => _playerInside > 0;
        public static float NoiseRadius { get; private set; } = 4.5f;

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (PlayerLocator.Current == null || other.transform != PlayerLocator.Current) return;
            _playerInside++;
            NoiseRadius = noiseRadius;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (PlayerLocator.Current == null || other.transform != PlayerLocator.Current) return;
            _playerInside = Mathf.Max(0, _playerInside - 1);
        }

        private void OnDisable() => _playerInside = 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad() => _playerInside = 0;
    }
}
