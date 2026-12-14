using UnityEngine;

namespace Lunina.Core
{
    /// <summary>
    /// Cheap global lookup for the active player, so AI and triggers don't call
    /// FindWithTag every frame. Player controllers register in OnEnable.
    /// </summary>
    public static class PlayerLocator
    {
        public static Transform Current { get; private set; }

        public static void Register(Transform player) => Current = player;

        public static void Unregister(Transform player)
        {
            if (Current == player) Current = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad() => Current = null;
    }
}
