using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Lunina.Dialogue
{
    /// <summary>One line as it is displayed: who speaks, what is said, for how long, optional voice clip.</summary>
    [Serializable]
    public sealed class DialogueLine
    {
        public string Speaker;
        [TextArea] public string Text;
        [Tooltip("Seconds on screen. 0 = derived from text length / voice clip.")]
        public float Duration;
        public AudioClip Voice;

        public DialogueLine(string speaker, string text, float duration = 0f, AudioClip voice = null)
        {
            Speaker = speaker;
            Text = text;
            Duration = duration;
            Voice = voice;
        }
    }

    /// <summary>
    /// A selectable line authored in source/dialogue/*.csv. The selector filters by Context and
    /// alert band, then picks by Weight while honouring per-line Cooldown.
    /// </summary>
    [Serializable]
    public sealed class DialogueEntry
    {
        public string Id;
        [Tooltip("Situation tag, e.g. patrol, chase_near, interact, seq_wake.")]
        public string Context;
        public string Speaker;
        [TextArea] public string Text;
        [Range(0f, 1f)] public float MinAlert;
        [Range(0f, 1f)] public float MaxAlert = 1f;
        [Min(0f)] public float Weight = 1f;
        [Tooltip("Seconds before this exact line may repeat for the same speaker.")]
        [Min(0f)] public float Cooldown = 20f;
        public float Duration;
        [Tooltip("Clip file name (no extension) under Assets/Audio/Dialogue. Resolved by the importer.")]
        public string AudioName;
        public AudioClip Voice;

        public bool Matches(string context, float alert) =>
            Context == context && alert >= MinAlert && alert <= MaxAlert;

        public DialogueLine ToLine(IReadOnlyDictionary<string, string> variables = null) =>
            new DialogueLine(Speaker, DialogueTemplate.Apply(Text, variables), Duration, Voice);
    }

    /// <summary>
    /// "{token}" substitution for template lines, e.g. "Я чую на тебе {loot}, {player}."
    /// Global values live in <see cref="Globals"/>; per-call values override them.
    /// </summary>
    public static class DialogueTemplate
    {
        public static readonly Dictionary<string, string> Globals = new Dictionary<string, string>
        {
            { "player", "Лу" }
        };

        private static readonly Regex Token = new Regex(@"\{(\w+)\}", RegexOptions.Compiled);

        public static string Apply(string text, IReadOnlyDictionary<string, string> variables = null)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0) return text;

            return Token.Replace(text, m =>
            {
                var key = m.Groups[1].Value;
                if (variables != null && variables.TryGetValue(key, out var v)) return v;
                return Globals.TryGetValue(key, out var g) ? g : m.Value;
            });
        }
    }
}
