using System.Collections;
using Lunina.Audio;
using Lunina.UI;
using Lunina.Utils;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lunina.Core.States
{
    // One shot per dialogue line. The scene is already loaded, but the simulation stays frozen.
    internal static class StoryCamera
    {
        private readonly struct Shot
        {
            public readonly string Target;
            public readonly float Size;
            public readonly float Rise;

            public Shot(string target, float size, float rise = 0)
            {
                Target = target;
                Size = size;
                Rise = rise;
            }
        }

        private static Shot[] Shots(string sequence)
        {
            switch (sequence)
            {
                case "seq_alley": return new[] {
                    new Shot("Player", 3.8f), new Shot("Getaway Van", 4.5f) };
                case "seq_wake": return new[] {
                    new Shot("Player", 1.8f), new Shot("Player", 3f),
                    new Shot("Cell Bars", 3.4f), new Shot("The Keeper", 2.6f),
                    new Shot("key", 2.4f), new Shot("Stairwell", 3.3f) };
                case "seq_stairs": return new[] {
                    new Shot("Player", 6f, 4f), new Shot("Top Door", 5f, 1f) };
                case "seq_ascend": return new[] {
                    new Shot("Player", 4f, 2f), new Shot("Moon", 5f),
                    new Shot("Laser Eye", 4.8f), new Shot("Body", 9f) };
                default: return new[] {
                    new Shot("Summit", 7f, 4f), new Shot("Player", 3.8f, 1f), new Shot("Moon", 4f) };
            }
        }

        public static IEnumerator Play(GameManager manager, string sequence)
        {
            var lines = manager.GetNarrative(sequence);
            if (sequence == "seq_ascend" && manager.PublicLine && lines.Count > 0)
            {
                var opening = manager.GetNarrative("seq_ascend_public");
                if (opening.Count > 0) lines[0] = opening[0];
            }
            var camera = Camera.main;
            if (camera == null || lines.Count == 0)
            {
                yield return manager.Dialogue.PlaySequenceRoutine(lines);
                yield break;
            }

            var rig = camera.GetComponent<CameraRig2D>();
            bool restoreRig = rig != null && rig.enabled;
            var original = camera.transform.position;
            float size = camera.orthographicSize;
            if (restoreRig) rig.enabled = false;
            var overlay = UiFactory.CreateCanvas("Cinema", manager.transform, 850);
            var matte = new Color(.018f, .014f, .035f);
            UiFactory.CreateImage("Top", overlay.transform, matte, new Vector2(0, .89f), Vector2.one);
            UiFactory.CreateImage("Bottom", overlay.transform, matte, Vector2.zero, new Vector2(1, .22f));
            UiFactory.CreateText("Skip", overlay.transform, 25, TextAnchor.MiddleRight, Color.white,
                new Vector2(.42f, .89f), new Vector2(.96f, 1)).text = "Пропустить   [Пробел / A]";
            var counter = UiFactory.CreateText("Shot", overlay.transform, 25, TextAnchor.MiddleLeft,
                new Color(1f, .74f, .38f), new Vector2(.04f, .89f), new Vector2(.4f, 1));
            var shots = Shots(sequence);
            var dialogue = manager.Dialogue;
            try
            {
                dialogue.Clear();
                if (sequence == "seq_wake" || sequence == "seq_ascend" || sequence == "seq_freedom" || sequence == "seq_victory")
                    manager.Audio.PlayLineSignal(sequence == "seq_freedom");
                dialogue.PlaySequence(lines);
                int last = -1;
                float elapsed = 0f;
                Vector3 center = original;
                var fade = manager.Fader.FadeIn(.35f);
                while (dialogue.SequenceIndex >= 0)
                {
                    if (Keyboard.current?.spaceKey.wasPressedThisFrame == true ||
                        Gamepad.current?.buttonSouth.wasPressedThisFrame == true)
                    {
                        AudioService.PlayCue(Sfx.UiClose);
                        break;
                    }
                    int i = dialogue.SequenceIndex;
                    var shot = shots[Mathf.Min(i, shots.Length - 1)];
                    if (last != i)
                    {
                        var target = GameObject.Find(shot.Target);
                        center = target != null ? target.transform.position : original;
                        center.z = original.z;
                        elapsed = 0f;
                        counter.text = $"LUNINA     /     {i + 1:00}   —   {lines.Count:00}";
                        last = i;
                    }
                    float t = Mathf.SmoothStep(0, 1, elapsed / Mathf.Max(1f, lines[i].Duration));
                    camera.transform.position = center + new Vector3(
                        (i % 2 == 0 ? 1 : -1) * (t - .5f) * shot.Size * .48f,
                        shot.Rise * t - shot.Size * .12f, 0);
                    camera.orthographicSize = shot.Size * Mathf.Lerp(1.14f, .92f, t);
                    if (fade != null && !fade.MoveNext()) fade = null;
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
                yield return manager.Fader.FadeOut(.35f);
            }
            finally
            {
                dialogue.Clear();
                Object.Destroy(overlay.gameObject);
                if (camera != null)
                {
                    camera.transform.position = original;
                    camera.orthographicSize = size;
                }
                if (restoreRig && rig != null) rig.enabled = true;
            }
        }
    }
}
