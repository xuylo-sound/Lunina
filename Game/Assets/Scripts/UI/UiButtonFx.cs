using Lunina.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Lunina.UI
{
    /// <summary>
    /// Juice for code-built buttons and sliders: grows a little and shows a red accent bar while selected,
    /// punches on click, and plays the hover / click sounds. Mouse hover selects the element, so mouse,
    /// keyboard and gamepad all share one highlight. Runs on unscaled time (works in the pause menu).
    /// </summary>
    public sealed class UiButtonFx : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
    {
        private const float SelectedScale = 1.06f;

        [SerializeField] private RectTransform accent;
        [SerializeField] private Sfx clickSound = Sfx.UiClick;

        private static float _silentUntil;

        private RectTransform _rect;
        private Selectable _selectable;
        private bool _selected;
        private float _punch;
        private float _scale = 1f;
        private float _accent;

        public void Configure(RectTransform accentBar, Sfx click)
        {
            accent = accentBar;
            clickSound = click;
        }

        /// <summary>Selects without the hover sound (used when a page opens and focuses its first button).</summary>
        public static void SelectSilently(Selectable selectable)
        {
            if (EventSystem.current == null || selectable == null) return;
            _silentUntil = Time.unscaledTime + 0.1f;
            EventSystem.current.SetSelectedGameObject(selectable.gameObject);
        }

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _selectable = GetComponent<Selectable>();
            if (_selectable is Button button) button.onClick.AddListener(OnClicked);
        }

        private void OnDisable()
        {
            _selected = false;
            _scale = 1f;
            _accent = 0f;
            _punch = 0f;
            Apply();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_selectable != null && _selectable.IsInteractable() && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (_selected) return;
            _selected = true;
            if (Time.unscaledTime >= _silentUntil) AudioService.PlayCue(Sfx.UiHover);
        }

        public void OnDeselect(BaseEventData eventData) => _selected = false;

        private void OnClicked()
        {
            _punch = 1f;
            AudioService.PlayCue(clickSound);
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            _scale = Mathf.Lerp(_scale, _selected ? SelectedScale : 1f, 1f - Mathf.Exp(-18f * dt));
            _accent = Mathf.Lerp(_accent, _selected ? 1f : 0f, 1f - Mathf.Exp(-16f * dt));
            _punch = Mathf.MoveTowards(_punch, 0f, dt * 5f);
            Apply();
        }

        private void Apply()
        {
            if (_rect == null) return;
            var punch = Mathf.Sin(_punch * Mathf.PI) * 0.08f;
            _rect.localScale = Vector3.one * (_scale - punch);
            if (accent != null) accent.localScale = new Vector3(1f, _accent, 1f);
        }
    }
}
