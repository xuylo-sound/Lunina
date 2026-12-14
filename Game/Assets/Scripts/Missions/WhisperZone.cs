using Lunina.Audio;
using Lunina.Core;
using Lunina.Vfx;
using UnityEngine;

namespace Lunina.Missions
{
    /// <summary>
    /// A step of the whispering staircase. The first time the player crosses it, it whispers one of its lines
    /// (the dollar rate, mostly) as faint floating text with a soft pop. Trigger collider.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class WhisperZone : MonoBehaviour
    {
        [SerializeField] private string[] lines = { "КУРС: 97,3 ₽" };
        [SerializeField] private Color color = new Color(0.75f, 0.85f, 0.8f);

        private bool _spoken;

        public void Configure(string[] whispers) => lines = whispers;

        private void Reset() => GetComponent<Collider2D>().isTrigger = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_spoken || PlayerLocator.Current == null || other.transform != PlayerLocator.Current || lines.Length == 0) return;
            _spoken = true;
            AudioService.Instance?.Play(Sfx.Popup, 0.5f);
            VfxService.Popup(lines[Random.Range(0, lines.Length)], (Vector2)other.transform.position + Vector2.up * 0.6f, color, 0.8f);
        }
    }
}
