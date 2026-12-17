using System.Collections;
using Lunina.Audio;
using Lunina.UI;
using Lunina.Vfx;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Lunina.Core.States
{
    /// <summary>
    /// The menu defaults to the finale theme after victory until the player chooses another track.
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
            Manager.Audio.PlayTheme(Manager.UseMenuOutro);

            var boot = !_booted;
            _booted = true;
            var bootStart = Time.realtimeSinceStartup;
            if (boot)
            {
                Manager.Fader.CutToBlack();
                Manager.Fader.ShowCaption(Logo);
                Manager.Fader.ShowEmblem(true);
                Manager.Fader.SetLoading(true);
            }

            yield return Manager.LoadScene(SceneNames.MainMenu);
            Time.timeScale = 1f;

            if (boot)
            {
                while (Time.realtimeSinceStartup - bootStart < BootSeconds) yield return null;
                Manager.Fader.SetLoading(false);
                Manager.Fader.HideCaption();
                Manager.Fader.ShowEmblem(false);
            }
            yield return Manager.Fader.FadeIn(1.2f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad() => _booted = false;

        public bool ShowPrologue { get; set; }

        public override IEnumerator Exit()
        {
            Manager.Audio.StopMusic(0.6f);
            yield return Manager.Fader.FadeOut(0.6f);
            Manager.Audio.StopMusic(0f);
            if (ShowPrologue) yield return Prologue.Play(Manager);
        }
    }

    public sealed class ReflectionState : GameState
    {
        public ReflectionState(GameManager m) : base(m) { }
        public override GameStateId Id => GameStateId.Reflection;
        public override IEnumerator Enter()
        {
            Manager.Fader.CutToBlack();
            Time.timeScale = 0;
            Manager.Audio.StopMusic(1f);
            var overlay = UiFactory.CreateCanvas("Reflection",Manager.transform,ScreenFader.SortingOrder+10);
            var image = UiFactory.CreateImage("Pool",overlay.transform,Color.white,
                new Vector2(.03f,.23f),new Vector2(.97f,.97f));
            image.preserveAspect = true;
            var toy = UiFactory.CreateImage("Water",overlay.transform,Color.white,Vector2.zero,Vector2.one);
            toy.sprite = Lunina.Missions.FinalArt.Load("GUN");
            toy.preserveAspect = true;
            var dialogue = Manager.Dialogue;
            dialogue.Clear();
            var script = Manager.GetNarrative("seq_water");
            PixelArt.Undertow hands=null;
            int i=0, last = -1;
            float age = 0;
            try
            {
                while (i<script.Count)
                {
                    if (Keyboard.current?.spaceKey.wasPressedThisFrame == true ||
                        Gamepad.current?.buttonSouth.wasPressedThisFrame == true) break;
                    if (PauseMenu.IsPaused) { yield return null; continue; }
                    if (last != i)
                    {
                        last = i;
                        age = 0;
                        dialogue.SetTimedCaption(script[i].Speaker+"    "+script[i].Text);
                        image.sprite = PixelArt.Reflection(i);
                        toy.enabled = i < 2;
                        if (i == 3)
                        {
                            hands=new PixelArt.Undertow(image.transform);
                            Manager.Audio.Play(Sfx.Splash);
                        }
                        if (i==4) hands?.Hide();
                        if (i == 4) Manager.Audio.PlayLineSignal(false);
                    }
                    age += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(age / script[i].Duration);
                    float y = .74f + .01f * Mathf.Sin(age*3);
                    toy.rectTransform.anchorMin = new Vector2(.30f,y-.12f);
                    toy.rectTransform.anchorMax = new Vector2(.60f,y+.12f);
                    toy.transform.localRotation = Quaternion.Euler(0,0,-9+4*t);
                    image.transform.localScale = Vector3.one*(1+(i>=2?.12f:.02f)*t);
                    if (i==3) hands.Draw(t);
                    if (i==4) image.color = Color.Lerp(Color.white, Color.black,t);
                    if (t>=1) i++;
                    yield return null;
                }
            }
            finally
            {
                dialogue.Clear();
                hands?.Dispose();
                Object.Destroy(overlay.gameObject);
            }
            Manager.ChangeState(GameStateId.LowerArchive);
        }
    }

    public sealed class EndingState : GameState
    {
        private const string Team = "Герман Палтусов, Петров Александр, Куц Даниил";
        private static readonly (string Role, string Name)[] Credits =
        {
            ("Спасибо за игру!", null),
            ("Авторство:", Team),
            ("Идея:", "Герман Палтусов"),
            ("Геймдизайнер:", "Герман Палтусов"),
            ("Программист:", "Петров Александр"),
            ("Саунддизайн:", "Куц Даниил"),
            ("Монтаж видео:", "Герман Палтусов"),
            ("Озвучка для видео:", Team),
            ("Main Menu Theme 1:", "Куц Даниил (quintum - aspersion)"),
            ("Main Menu Theme 2:", "Куц Даниил (quintum - sense of serenity)"),
            ("Boss Fight Theme 1:", "Куц Даниил (quintum - syringe)")
        };

        // One block crosses the screen in ten seconds, independent of resolution.
        private const float Travel = 10f;
        private const float Interval = 2.35f;

        public EndingState(GameManager m) : base(m) { }
        public override GameStateId Id => GameStateId.Ending;

        public override IEnumerator Enter()
        {
            Manager.Fader.CutToBlack();
            Manager.Fader.HideCaption();
            Time.timeScale = 0f;
            var canvas = UiFactory.CreateCanvas("EndingCredits", Manager.transform, ScreenFader.SortingOrder + 10);
            canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 1f;
            var blocks = new RectTransform[Credits.Length];
            var fades = new CanvasGroup[blocks.Length];
            var ivory = new Color(0.96f, 0.93f, 0.86f);
            var gold = new Color(0.91f, 0.68f, 0.38f);
            for (int i = 0; i < blocks.Length; i++)
            {
                var block = UiFactory.CreateRect("Credit " + i, canvas.transform, Vector2.zero, Vector2.one);
                blocks[i] = block;
                fades[i] = block.gameObject.AddComponent<CanvasGroup>();
                var (role, name) = Credits[i];
                if (name == null)
                    Line(block, role, 76, ivory, 0f, 1f);
                else
                {
                    Line(block, role, 38, gold, 0.57f, 1f);
                    Line(block, name, 52, ivory, 0f, 0.57f);
                }
            }

            try
            {
                float duration = Travel + Interval * (blocks.Length - 1);
                for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
                {
                    if (Keyboard.current?.spaceKey.wasPressedThisFrame == true) break;
                    for (int i = 0; i < blocks.Length; i++)
                    {
                        float progress = Mathf.Clamp01((t - i * Interval) / Travel);
                        float y = Mathf.Lerp(1.09f, -0.09f, progress);
                        blocks[i].anchorMin = new Vector2(0.05f, y - 0.09f);
                        blocks[i].anchorMax = new Vector2(0.95f, y + 0.09f);
                        fades[i].alpha = Mathf.SmoothStep(0f, 1f, Mathf.Min(progress, 1f - progress) / 0.16f);
                    }
                    yield return null;
                }
            }
            finally
            {
                Object.Destroy(canvas.gameObject);
            }
            Manager.ChangeState(GameStateId.MainMenu);
        }

        private static void Line(RectTransform parent, string value, int size, Color color, float bottom, float top)
        {
            var text = UiFactory.CreateText("Line", parent, size, TextAnchor.MiddleCenter, color,
                new Vector2(0, bottom), new Vector2(1, top));
            text.text = value;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 18;
            text.resizeTextMaxSize = size;
        }
    }
}
