using System.Collections;
using Lunina.Audio;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lunina.Core.States
{
    /// <summary>
    /// Main menu: hero and the Keeper on screen, no music (only the Keeper's quiet mutterings).
    /// The first visit after launch shows the boot screen: the logo over black with the loading indicator.
    /// </summary>
    public sealed class MainMenuState : GameState
    {
        public const string Logo = "LUNINA";
        private const float BootSeconds = 1.6f;
        private static bool _booted;

        public MainMenuState(GameManager m) : base(m) { }
        public override GameStateId Id => GameStateId.MainMenu;

        public override IEnumerator Enter()
        {
            Manager.Dialogue.Clear();
            Manager.Audio.StopMusic(1f);

            var boot = !_booted;
            _booted = true;
            var bootStart = Time.realtimeSinceStartup;
            if (boot)
            {
                Manager.Fader.CutToBlack();
                Manager.Fader.ShowCaption(Logo);
                Manager.Fader.ShowEmblem(true);
                Manager.Fader.SetLoading(true);
                Manager.Audio.Play(Sfx.LoadingTick);
            }

            yield return Manager.LoadScene(SceneNames.MainMenu);
            Time.timeScale = 1f;

            if (boot)
            {
                while (Time.realtimeSinceStartup - bootStart < BootSeconds) yield return null;
                Manager.Fader.SetLoading(false);
                Manager.Fader.HideCaption();
                Manager.Fader.ShowEmblem(false);
                Manager.Audio.Play(Sfx.Whoosh);
            }
            yield return Manager.Fader.FadeIn(1.2f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad() => _booted = false;

        public bool ShowPrologue { get; set; }

        public override IEnumerator Exit()
        {
            yield return Manager.Fader.FadeOut(0.6f);
            if (ShowPrologue) yield return Prologue.Play(Manager);
        }
    }

    /// <summary>
    /// After the victory text: a full-screen ending card ("ЛУ СВОБОДЕН"). Any key / click / gamepad button
    /// (after a short delay), or a timeout, returns to the main menu.
    /// </summary>
    public sealed class EndingState : GameState
    {
        public const string EndingText = "ЛУ СВОБОДЕН";
        private const float MinSeconds = 2f;
        private const float MaxSeconds = 12f;

        public EndingState(GameManager m) : base(m) { }
        public override GameStateId Id => GameStateId.Ending;

        public override IEnumerator Enter()
        {
            Manager.Fader.CutToBlack();
            Manager.Fader.ShowCaption(Manager.PublicLine ? "ВСЕ НА СВЯЗИ" : EndingText);
            Manager.Audio.Play(Sfx.EndingPop);

            var start = Time.realtimeSinceStartup;
            while (true)
            {
                var elapsed = Time.realtimeSinceStartup - start;
                if (elapsed >= MaxSeconds || (elapsed >= MinSeconds && AnyInput())) break;
                yield return null;
            }

            Manager.Fader.HideCaption();
            Manager.ChangeState(GameStateId.MainMenu);
        }

        private static bool AnyInput()
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
            var pad = Gamepad.current;
            return pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame);
        }
    }
}
