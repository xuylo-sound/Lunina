using System.Collections;
using System.Collections.Generic;
using Lunina.Audio;
using Lunina.Core;
using Lunina.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Lunina.Dialogue
{
    /// <summary>Ask the DialogueSystem to show a subtitle. Publish via <see cref="DialogueSystem.Say"/>.</summary>
    public struct SubtitleRequestEvent
    {
        public DialogueLine Line;
        /// <summary>Higher interrupts lower. Ambient barks use 0, scripted beats ~5.</summary>
        public int Priority;
        /// <summary>Optional positional source for the voice clip (the NPC's mouth). Null = 2D.</summary>
        public AudioSource Emitter;
    }

    /// <summary>
    /// On-screen subtitles with a typewriter reveal, a speaker label and optional voice playback.
    ///
    /// Two entry points:
    ///  - Event bus (<see cref="SubtitleRequestEvent"/>): fire-and-forget barks from NPCs/triggers. These queue
    ///    briefly, can be interrupted by higher priority, and are dropped while a narrative sequence runs.
    ///  - <see cref="PlaySequenceRoutine"/>: blocking narrative beats (used by GameStates over black screens).
    /// </summary>
    public sealed class DialogueSystem : MonoBehaviour
    {
        public const int SortingOrder = 950; // above the fader so text reads over black

        [SerializeField] private float charactersPerSecond = 40f;
        [SerializeField] private float minLineSeconds = 1.6f;
        [SerializeField] private float secondsPerCharacter = 0.055f;
        [SerializeField] private int maxQueuedBarks = 2;

        private readonly Queue<SubtitleRequestEvent> _queue = new Queue<SubtitleRequestEvent>();
        private CanvasGroup _group;
        private Canvas _subtitles;
        private RectTransform _panel;
        private bool _upper;
        private string _timedCaption;
        private bool _raiseCaption;

        // These scenes already have a timeline. Only restart the typewriter when the cue changes.
        public void SetTimedCaption(string cue,bool raise=false)
        {
            _raiseCaption=raise;
            if(string.IsNullOrEmpty(cue)) cue=null;
            if(cue==_timedCaption) return;
            Clear();
            if(string.IsNullOrEmpty(cue)) return;
            _timedCaption=cue;
            _raiseCaption=raise;
            int split=cue.IndexOf("    ",System.StringComparison.Ordinal);
            string speaker=split<0 ? "ЛУ" : cue.Substring(0,split);
            string body=split<0 ? cue : cue.Substring(split+4);
            PlaySequence(new[]{new DialogueLine(speaker,body,60)});
        }
        private Camera _camera;

        private void LateUpdate()
        {
            if (_group.alpha == 0f) return;
            if (_subtitles.enabled == PauseMenu.IsPaused)
                _subtitles.enabled = !PauseMenu.IsPaused;
        }

        private void PositionLine()
        {
            if (_camera == null) _camera = Camera.main;
            var player = PlayerLocator.Current;
            bool high = _raiseCaption;
            if (Time.timeScale > 0 && player != null && _camera != null)
            {
                float y = _camera.WorldToViewportPoint(player.position).y;
                high = y < (_upper ? .4f : .28f);
            }
            if (_upper == high) return;
            _upper = high;
            _panel.anchorMin = new Vector2(.15f, high ? .70f : .05f);
            _panel.anchorMax = new Vector2(.85f, high ? .85f : .2f);
        }
        private Text _speaker;
        private Text _body;
        private AudioSource _voice2D;
        private AudioSource _typing;

        private Coroutine _barkRoutine;
        private Coroutine _sequenceRoutine;
        private int _currentPriority = int.MinValue;
        private bool _sequenceActive;

        public int SequenceIndex { get; private set; } = -1;
        public bool IsBusy => _barkRoutine != null || _sequenceActive;

        /// <summary>Convenience for gameplay code: publish a subtitle request on the bus.</summary>
        public static void Say(DialogueLine line, int priority = 0, AudioSource emitter = null) =>
            EventBus.Publish(new SubtitleRequestEvent { Line = line, Priority = priority, Emitter = emitter });

        private void Awake()
        {
            BuildUi();
            _voice2D = gameObject.AddComponent<AudioSource>();
            _voice2D.playOnAwake = false;
            _voice2D.spatialBlend = 0f;

            _typing = gameObject.AddComponent<AudioSource>();
            _typing.playOnAwake = false;
            _typing.loop = true;
            _typing.spatialBlend = 0f;
        }

        public void PauseAudio(bool paused)
        {
            if (paused)
            {
                _voice2D.Pause();
                _typing.Pause();
            }
            else
            {
                _voice2D.UnPause();
                _typing.UnPause();
            }
        }

        private void OnEnable() => EventBus.Subscribe<SubtitleRequestEvent>(OnSubtitleRequest);
        private void OnDisable() => EventBus.Unsubscribe<SubtitleRequestEvent>(OnSubtitleRequest);

        private void BuildUi()
        {
            var canvas = UiFactory.CreateCanvas("SubtitleCanvas", transform, SortingOrder);
            _subtitles = canvas;
            var panel = UiFactory.CreateImage("Panel", canvas.transform, new Color(.018f,.015f,.046f,.89f),
                new Vector2(0.15f, 0.05f), new Vector2(0.85f, 0.2f));

            _panel = panel.rectTransform;
            UiFactory.CreateImage("Signal", _panel, new Color(.98f,.3f,.23f), Vector2.zero,new Vector2(.004f,1));
            _speaker = UiFactory.CreateText("Speaker", panel.transform, 30, TextAnchor.UpperLeft,
                new Color(1f, .47f, .37f), new Vector2(0f, 0.7f), Vector2.one, new Vector2(24f, 0f), new Vector2(-24f, -8f));
            _speaker.fontStyle = FontStyle.Bold;
            _body = UiFactory.CreateText("Body", panel.transform, 36, TextAnchor.UpperLeft,
                new Color(0.92f, 0.9f, 0.84f), Vector2.zero, new Vector2(1f, 0.72f), new Vector2(24f, 12f), new Vector2(-24f, 0f));

            _body.resizeTextForBestFit = true;
            _body.resizeTextMinSize = 22;
            _body.resizeTextMaxSize = 35;
            _body.verticalOverflow = VerticalWrapMode.Truncate;
            _group = canvas.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
        }

        // ---------- Barks via event bus ----------

        private void OnSubtitleRequest(SubtitleRequestEvent request)
        {
            if (request.Line == null || string.IsNullOrEmpty(request.Line.Text) || _sequenceActive) return;

            if (_barkRoutine == null)
            {
                _barkRoutine = StartCoroutine(BarkRoutine(request));
            }
            else if (request.Priority > _currentPriority)
            {
                StopCoroutine(_barkRoutine);
                _barkRoutine = StartCoroutine(BarkRoutine(request));
            }
            else if (_queue.Count < maxQueuedBarks)
            {
                _queue.Enqueue(request);
            }
        }

        private IEnumerator BarkRoutine(SubtitleRequestEvent request)
        {
            while (true)
            {
                _currentPriority = request.Priority;
                yield return ShowLine(request.Line, request.Emitter);

                if (_queue.Count == 0) break;
                request = _queue.Dequeue();
            }

            Hide();
            _currentPriority = int.MinValue;
            _barkRoutine = null;
        }

        // ---------- Narrative sequences ----------

        /// <summary>Fire-and-forget version of <see cref="PlaySequenceRoutine"/>.</summary>
        public void PlaySequence(IReadOnlyList<DialogueLine> lines)
        {
            if (lines == null || lines.Count == 0) return;
            if (_sequenceRoutine != null) StopCoroutine(_sequenceRoutine); // a new level's intro replaces the old one
            _sequenceRoutine = StartCoroutine(PlaySequenceRoutine(lines));
        }

        /// <summary>Plays lines back to back, blocking barks until done. Yield on it to wait.</summary>
        public IEnumerator PlaySequenceRoutine(IReadOnlyList<DialogueLine> lines)
        {
            if (lines == null || lines.Count == 0) yield break;

            StopBarks();
            _sequenceActive = true;
            for (int i = 0; i < lines.Count; i++)
            {
                SequenceIndex = i;
                yield return ShowLine(lines[i], null);
            }
            SequenceIndex = -1;
            _sequenceActive = false;
            Hide();
        }

        /// <summary>Stops everything and hides the subtitle immediately.</summary>
        public void Clear()
        {
            _timedCaption=null;
            _raiseCaption=false;
            StopBarks();
            if (_sequenceRoutine != null) StopCoroutine(_sequenceRoutine);
            _sequenceRoutine = null;
            SequenceIndex = -1;
            _sequenceActive = false;
            _voice2D.Stop();
            Hide();
        }

        private void StopBarks()
        {
            if (_barkRoutine != null) StopCoroutine(_barkRoutine);
            _barkRoutine = null;
            _queue.Clear();
            _currentPriority = int.MinValue;
        }

        // ---------- Presentation ----------

        private IEnumerator ShowLine(DialogueLine line, AudioSource emitter)
        {
            PositionLine();
            _speaker.text = line.Speaker ?? string.Empty;
            _body.text = string.Empty;
            _group.alpha = 1f;

            if (line.Voice != null)
            {
                if (emitter != null) emitter.PlayOneShot(line.Voice, GameSettings.VoiceVolume);
                else _voice2D.PlayOneShot(line.Voice, GameSettings.VoiceVolume);
            }

            var text = line.Text ?? string.Empty;
            var hold = line.Duration > 0f
                ? line.Duration
                : Mathf.Max(minLineSeconds, text.Length * secondsPerCharacter, line.Voice != null ? line.Voice.length : 0f);

            // Typewriter reveal (unscaled so it works during pauses / transitions), with the typing sound looping.
            var elapsed = 0f;
            var speed = charactersPerSecond * GameSettings.TextSpeed;
            // A fixed cinematic cue must finish typing before the next frame of dialogue.
            if (_timedCaption != null) speed = Mathf.Max(speed, text.Length / 1.25f);
            var revealTime = text.Length / Mathf.Max(1f, speed);
            StartTypingSound();
            while (elapsed < revealTime)
            {
                if (PauseMenu.IsPaused) { yield return null; continue; }
                elapsed += Time.unscaledDeltaTime;
                var count = Mathf.Clamp(Mathf.FloorToInt(elapsed * speed), 0, text.Length);
                if (count != _body.text.Length) _body.text = text.Substring(0, count);
                yield return null;
            }

            _body.text = text;
            _typing.Stop();
            for (float left = Mathf.Max(.65f, hold - revealTime); left > 0f;)
            {
                yield return null;
                if (!PauseMenu.IsPaused) left -= Time.unscaledDeltaTime;
            }
        }

        private void StartTypingSound()
        {
            if (AudioService.Instance != null && AudioService.Instance.ThemeOnly) return;
            var cue = AudioService.Instance != null && AudioService.Instance.Library != null
                ? AudioService.Instance.Library.Text
                : null;
            var clip = cue?.Pick();
            if (clip == null) return;

            _typing.clip = clip;
            _typing.volume = cue.Volume * GameSettings.Volume(cue.Category);
            _typing.time = Random.Range(0f, clip.length * 0.5f); // vary the start so lines don't sound identical
            _typing.Play();
        }

        private void Hide()
        {
            _typing.Stop();
            _group.alpha = 0f;
            _speaker.text = _body.text = string.Empty;
        }
    }
}
