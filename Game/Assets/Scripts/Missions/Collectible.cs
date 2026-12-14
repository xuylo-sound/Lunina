using Lunina.Audio;
using Lunina.Combat;
using Lunina.Core;
using Lunina.Player;
using Lunina.Vfx;
using UnityEngine;

namespace Lunina.Missions
{
    /// <summary>
    /// Pick-up that counts towards the scene's <see cref="ObjectiveTracker"/> (loot bags, gold, the dungeon key).
    /// Needs a trigger Collider2D so the Interactor can find it.
    /// </summary>
    public sealed class Collectible : MonoBehaviour, IInteractable
    {
        [SerializeField] private string itemName = "Добыча";
        [SerializeField, Min(1)] private int value = 1;
        [Tooltip("Optional override; otherwise the global TakeLoot cue plays.")]
        [SerializeField] private AudioClip pickupSound;
        [Tooltip("Extra layer on top of TakeLoot (coin jingle, key chime). StartLevel = none.")]
        [SerializeField] private Sfx accentSound = Sfx.StartLevel;
        [SerializeField] private bool hasAccent;
        [Tooltip("Floating text on pick-up ({value} = value). Empty = \"+value\".")]
        [SerializeField] private string popupText = "";
        [SerializeField] private Color popupColor = new Color(1f, 0.85f, 0.3f);

        private void Awake() => PixelArt.DressItem(GetComponent<SpriteRenderer>());

        public string Prompt => $"Взять: {itemName}";

        public void Configure(string newName, int newValue)
        {
            itemName = newName;
            value = newValue;
        }

        [Tooltip("Picked up by walking into it (platformer levels have no Interactor).")]
        [SerializeField] private bool collectOnTouch;

        [SerializeField] private bool checkpoint;
        public bool IsCheckpoint => checkpoint;
        public void CollectOnTouch(bool savePosition = false)
        {
            collectOnTouch = true;
            checkpoint = savePosition;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!collectOnTouch || PlayerLocator.Current == null || other.transform != PlayerLocator.Current) return;
            Interact(null);
        }

        public void ConfigureFeedback(Sfx accent, string popup, Color color)
        {
            accentSound = accent;
            hasAccent = true;
            popupText = popup;
            popupColor = color;
        }

        public bool CanInteract(Interactor interactor) => isActiveAndEnabled;

        public void Interact(Interactor interactor)
        {
            if (!isActiveAndEnabled) return;
            // The central coin sits over a safe, fixed platform in the shaft.
            if (checkpoint && PlayerLocator.Current != null)
                PlayerLocator.Current.GetComponent<PlayerHealthRelay>()?.SaveCheckpoint(transform.position);
            if (pickupSound != null) AudioService.Instance?.Play(pickupSound);
            else AudioService.Instance?.Play(Sfx.TakeLoot);
            if (hasAccent) AudioService.Instance?.Play(accentSound);
            VfxService.Play(VfxKind.LootSparkle, transform.position);
            VfxService.Play(VfxKind.CoinBurst, transform.position);
            VfxService.Popup(string.IsNullOrEmpty(popupText) ? $"+{value}" : popupText.Replace("{value}", value.ToString()),
                transform.position, popupColor);
            EventBus.Publish(new CollectibleCollectedEvent { ItemName = itemName, Value = value });
            gameObject.SetActive(false);
        }
    }
}
