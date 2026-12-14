using System.Collections;
using Lunina.Audio;
using Lunina.Dialogue;
using Lunina.Vfx;
using UnityEngine;

namespace Lunina.Core.States
{
    /// <summary>
    /// Narrative interstitial between missions: goes to black (instantly or with a fade), loads the
    /// next scene while the screen is black, plays a camera sequence with subtitles, then
    /// hands over to the next mission state (which does its own fade-in).
    /// </summary>
    public class TransitionState : GameState
    {
        private readonly GameStateId _id;
        private readonly GameStateId _next;
        private readonly string _nextScene;
        private readonly string _sequence;
        private readonly bool _abruptCut;
        private readonly float _holdSeconds;

        public TransitionState(GameManager manager, GameStateId id, GameStateId next, string nextScene,
            string sequence, bool abruptCut, float holdSeconds) : base(manager)
        {
            _id = id;
            _next = next;
            _nextScene = nextScene;
            _sequence = sequence;
            _abruptCut = abruptCut;
            _holdSeconds = holdSeconds;
        }

        public override GameStateId Id => _id;

        public override IEnumerator Enter()
        {
            // Freeze gameplay while the screen is black: the next scene loads "asleep".
            Time.timeScale = 0f;

            if (_abruptCut)
            {
                // No easing at all: one frame the street, the next frame nothing (music included), and one hard "cut".
                Manager.Fader.CutToBlack();
                Manager.Audio.StopMusic(0f);
                Manager.Dialogue.Clear();
                Manager.Audio.Play(Sfx.CutToBlack);
            }
            else
            {
                Manager.Dialogue.Clear(); // the previous level's intro must not run on into the interstitial
                Manager.Audio.StopMusic(1.2f);
                Manager.Audio.Play(Sfx.Whoosh);
                yield return Manager.Fader.FadeOut(1.2f);
            }

            yield return Manager.LoadScene(_nextScene);
            yield return new WaitForSecondsRealtime(_holdSeconds);
            yield return StoryCamera.Play(Manager, _sequence);

            Manager.ChangeState(_next);
        }
    }

    /// <summary>Fade out, show what happened, then retry the mission that was failed.</summary>
    public sealed class GameOverState : GameState
    {
        public GameOverState(GameManager m) : base(m) { }
        public override GameStateId Id => GameStateId.GameOver;

        public override IEnumerator Enter()
        {
            Manager.Audio.DuckMusic(0.3f, 0.8f); // restored when the mission restarts
            Manager.Audio.Play(Sfx.GameOver);
            PostFxService.Pulse(new Color(0.6f, 0f, 0.05f), 1f, 1.2f);
            yield return Manager.Fader.FadeOut(0.8f);
            Time.timeScale = 0f;
            Manager.Dialogue.Clear();

            var lines = Manager.GetNarrative("seq_gameover");
            if (!string.IsNullOrEmpty(Manager.LastDefeatCause))
                lines.Insert(0, new DialogueLine("", Manager.LastDefeatCause, 2f));

            yield return Manager.Dialogue.PlaySequenceRoutine(lines);

            // Force a reload so the retried mission starts from a clean scene.
            Manager.ForceReloadNextScene = true;
            Manager.ChangeState(Manager.RetryState);
        }
    }

    public sealed class VictoryState : GameState
    {
        public VictoryState(GameManager m) : base(m) { }
        public override GameStateId Id => GameStateId.Victory;

        public override IEnumerator Enter()
        {
            Manager.Audio.StopMusic(2.5f);
            Manager.Audio.Play(Sfx.Victory);
            if (PlayerLocator.Current != null) VfxService.Play(VfxKind.Confetti, PlayerLocator.Current.position, null, 2f);
            yield return Manager.Fader.FadeOut(2.5f);
            Time.timeScale = 0f;
            yield return StoryCamera.Play(Manager, "seq_victory");
            Manager.ChangeState(GameStateId.Ending);
        }
    }
}
