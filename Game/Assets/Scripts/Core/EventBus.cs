using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lunina.Core
{
    /// <summary>
    /// Minimal type-safe publish/subscribe bus. Events are plain structs (see GameEvents.cs),
    /// so publishing allocates nothing. Systems talk through this instead of holding references
    /// to each other (e.g. an NPC asks for a subtitle without knowing the DialogueSystem exists).
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, Delegate> Handlers = new Dictionary<Type, Delegate>();

        public static void Subscribe<T>(Action<T> handler) where T : struct
        {
            var type = typeof(T);
            Handlers[type] = Handlers.TryGetValue(type, out var existing)
                ? Delegate.Combine(existing, handler)
                : handler;
        }

        public static void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            var type = typeof(T);
            if (!Handlers.TryGetValue(type, out var existing)) return;

            var remaining = Delegate.Remove(existing, handler);
            if (remaining == null) Handlers.Remove(type);
            else Handlers[type] = remaining;
        }

        public static void Publish<T>(T evt) where T : struct
        {
            if (Handlers.TryGetValue(typeof(T), out var d))
                ((Action<T>)d).Invoke(evt);
        }

        /// <summary>Resets the bus when entering play mode (supports "Enter Play Mode Options" without domain reload).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad() => Handlers.Clear();
    }
}
