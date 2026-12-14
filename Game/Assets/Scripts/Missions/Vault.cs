using Lunina.Audio;
using Lunina.Core;
using Lunina.Player;
using Lunina.Vfx;
using UnityEngine;

namespace Lunina.Missions
{
    /// <summary>
    /// Hold-to-crack vault door. Cracking is noisy: while held it pulses <see cref="NoiseEvent"/>s,
    /// so a guard on patrol nearby will come to investigate. Once open, the door collider is disabled
    /// and the loot behind it becomes available.
    /// </summary>
    public sealed class Vault : MonoBehaviour, IHoldInteractable
    {
        [SerializeField] private float holdSeconds = 3f;
        [SerializeField] private float noiseRadius = 6f;
        [SerializeField] private float noiseInterval = 0.6f;
        [SerializeField] private Collider2D doorCollider;
        [SerializeField] private SpriteRenderer doorRenderer;
        [SerializeField] private GameObject[] contents;
        [SerializeField] private Color openColor = new Color(0.15f, 0.15f, 0.18f);

        private bool _open;
        private float _nextNoiseTime;

        public string Prompt => "Взломать хранилище";
        public float HoldSeconds => holdSeconds;

        public void Configure(Collider2D door, SpriteRenderer doorSprite, GameObject[] loot)
        {
            doorCollider = door;
            doorRenderer = doorSprite;
            contents = loot;
        }

        private void Awake()
        {
            foreach (var item in contents ?? new GameObject[0]) if (item != null) item.SetActive(false);
        }

        public bool CanInteract(Interactor interactor) => !_open;

        public void OnHoldProgress(Interactor interactor, float progress)
        {
            if (Time.time < _nextNoiseTime) return;
            _nextNoiseTime = Time.time + noiseInterval;
            EventBus.Publish(new NoiseEvent { Position = transform.position, Radius = noiseRadius });
            // The dial clicks faster-sounding (higher) as the lock gives.
            AudioService.Instance?.Play(Sfx.VaultTick, 0.7f + 0.3f * progress);
            VfxService.Play(VfxKind.PunchImpact, (Vector2)transform.position + Random.insideUnitCircle * 0.3f, null, 0.3f);
        }

        public void OnHoldCancelled(Interactor interactor) { }

        public void Interact(Interactor interactor)
        {
            if (_open) return;
            _open = true;
            Lunina.Core.States.MissionState.Note("beat_vault");

            if (doorCollider != null) doorCollider.enabled = false;
            if (doorRenderer != null) doorRenderer.color = openColor;
            foreach (var item in contents ?? new GameObject[0]) if (item != null) item.SetActive(true);

            EventBus.Publish(new CameraShakeEvent { Amplitude = 0.25f, Duration = 0.35f });
            VfxService.Play(VfxKind.VaultBurst, transform.position);
            VfxService.Popup("ОТКРЫТО!", transform.position, new Color(1f, 0.85f, 0.3f), 1.2f);
            AudioService.Instance?.Play(Sfx.VaultOpen);
            PostFxService.Pulse(new Color(1f, 0.8f, 0.3f), 0.35f, 0.5f);
        }
    }
}
