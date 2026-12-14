using Lunina.Combat;
using Lunina.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Lunina.Boss
{
    /// <summary>
    /// Top-of-screen boss health bar with a delayed "chip" layer that drains after each hit.
    /// Builds its own canvas, so it exists only while the boss scene is loaded.
    /// </summary>
    public sealed class BossHealthBar : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private string bossName = "КОЛОСС";
        [SerializeField] private float chipDelay = 0.4f;
        [SerializeField] private float chipSpeed = 0.6f;

        private BossController _boss;
        private Canvas _canvas;
        private Text _label;
        private BossPhase _shownPhase;
        private bool _window;
        private RectTransform _fill;
        private RectTransform _chip;
        private float _target = 1f;
        private float _chipValue = 1f;
        private float _chipWaitUntil;

        public void Configure(Health bossHealth, string displayName)
        {
            health = bossHealth;
            bossName = displayName;
        }

        private void Awake()
        {
            if (health == null) health = GetComponent<Health>();

            _boss = GetComponent<BossController>();
            _canvas = UiFactory.CreateCanvas("BossBarCanvas", transform, 110);
            var canvas = _canvas.transform;
            UiFactory.CreateText("Name", canvas, 30, TextAnchor.LowerCenter, new Color(0.92f, 0.88f, 0.8f),
                new Vector2(0.2f, 0.93f), new Vector2(0.8f, 0.97f));
            _label = canvas.Find("Name").GetComponent<Text>();
            _label.text = bossName;

            var bg = UiFactory.CreateImage("Background", canvas, new Color(0.05f, 0.03f, 0.05f, 0.85f),
                new Vector2(0.2f, 0.9f), new Vector2(0.8f, 0.925f));
            _chip = UiFactory.CreateImage("Chip", bg.transform, new Color(0.95f, 0.85f, 0.7f), Vector2.zero, Vector2.one,
                new Vector2(3f, 3f), new Vector2(-3f, -3f)).rectTransform;
            _fill = UiFactory.CreateImage("Fill", bg.transform, new Color(0.7f, 0.05f, 0.1f), Vector2.zero, Vector2.one,
                new Vector2(3f, 3f), new Vector2(-3f, -3f)).rectTransform;
        }

        private void OnEnable()
        {
            if (health != null) health.Changed += OnChanged;
        }

        private void OnDisable()
        {
            if (health != null) health.Changed -= OnChanged;
        }

        private void OnChanged(int current, int max)
        {
            _target = Mathf.Clamp01((float)current / max);
            _chipWaitUntil = Time.time + chipDelay;
        }

        private void Update()
        {
            bool show = !PauseMenu.IsPaused && Time.timeScale > 0;
            if (_canvas.enabled != show) _canvas.enabled = show;
            if (!show) return;
            if (_boss != null)
            {
                bool opening = _boss.State == BossState.Recovering;
                if (_shownPhase != _boss.CurrentPhase || opening != _window)
                {
                    _shownPhase = _boss.CurrentPhase;
                    _window = opening;
                    _label.text = opening ? "УЯЗВИМ   /   J • ЛКМ • X" : $"{bossName}    /    {_shownPhase?.Name}";
                    _label.color = opening ? new Color(1f,.88f,.38f) : Color.white;
                    _fill.GetComponent<Image>().color = opening ? new Color(.95f,.6f,.2f) : new Color(.7f,.05f,.1f);
                }
            }
            _fill.anchorMax = new Vector2(_target, 1f);
            if (Time.time >= _chipWaitUntil)
                _chipValue = Mathf.MoveTowards(_chipValue, _target, chipSpeed * Time.deltaTime);
            _chip.anchorMax = new Vector2(Mathf.Max(_chipValue, _target), 1f);
        }
    }
}
