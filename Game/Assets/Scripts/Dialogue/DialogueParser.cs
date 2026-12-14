using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Lunina.Dialogue
{
    /// <summary>
    /// Lightweight offline parser for dialogue authored in source/dialogue.
    ///
    /// CSV: first row is a header; columns matched by name (any order, case-insensitive):
    ///   id, context, speaker, text, min_alert, max_alert, weight, cooldown, duration, audio
    /// Quoted fields may contain commas, newlines and "" escapes. Rows starting with # are comments.
    /// Numbers always use '.' as the decimal separator, regardless of system locale.
    ///
    /// JSON: { "entries": [ { "id": "...", "context": "...", ... } ] } with the same field names.
    /// </summary>
    public static class DialogueParser
    {
        public static List<DialogueEntry> Parse(string content, string sourceName = "dialogue")
        {
            if (string.IsNullOrWhiteSpace(content)) return new List<DialogueEntry>();
            return content.TrimStart().StartsWith("{") ? ParseJson(content) : ParseCsv(content, sourceName);
        }

        public static List<DialogueEntry> ParseCsv(string csv, string sourceName = "dialogue")
        {
            var result = new List<DialogueEntry>();
            var rows = SplitCsv(csv);
            if (rows.Count == 0) return result;

            var header = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < rows[0].Count; i++) header[rows[0][i].Trim()] = i;

            if (!header.ContainsKey("context") || !header.ContainsKey("text"))
            {
                Debug.LogError($"[DialogueParser] {sourceName}: header must contain at least 'context' and 'text'.");
                return result;
            }

            for (var r = 1; r < rows.Count; r++)
            {
                var row = rows[r];
                if (row.Count == 0 || (row.Count == 1 && string.IsNullOrWhiteSpace(row[0]))) continue;
                if (row[0].TrimStart().StartsWith("#")) continue;

                string Col(string name) =>
                    header.TryGetValue(name, out var idx) && idx < row.Count ? row[idx].Trim() : string.Empty;

                result.Add(new DialogueEntry
                {
                    Id = string.IsNullOrEmpty(Col("id")) ? $"{sourceName}_{r}" : Col("id"),
                    Context = Col("context"),
                    Speaker = Col("speaker"),
                    Text = Col("text"),
                    MinAlert = Float(Col("min_alert"), 0f),
                    MaxAlert = Float(Col("max_alert"), 1f),
                    Weight = Float(Col("weight"), 1f),
                    Cooldown = Float(Col("cooldown"), 20f),
                    Duration = Float(Col("duration"), 0f),
                    AudioName = Col("audio")
                });
            }

            return result;
        }

        [Serializable]
        private sealed class JsonEntry
        {
            public string id, context, speaker, text, audio;
            public float min_alert = 0f, max_alert = 1f, weight = 1f, cooldown = 20f, duration;
        }

        [Serializable]
        private sealed class JsonRoot
        {
            public JsonEntry[] entries;
        }

        public static List<DialogueEntry> ParseJson(string json)
        {
            var result = new List<DialogueEntry>();
            var root = JsonUtility.FromJson<JsonRoot>(json);
            if (root?.entries == null) return result;

            foreach (var e in root.entries)
            {
                result.Add(new DialogueEntry
                {
                    Id = e.id, Context = e.context, Speaker = e.speaker, Text = e.text,
                    MinAlert = e.min_alert, MaxAlert = e.max_alert, Weight = e.weight,
                    Cooldown = e.cooldown, Duration = e.duration, AudioName = e.audio
                });
            }

            return result;
        }

        private static float Float(string s, float fallback) =>
            float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : fallback;

        /// <summary>RFC 4180-style splitter: handles quotes, escaped quotes and newlines inside quotes.</summary>
        private static List<List<string>> SplitCsv(string csv)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            var field = new StringBuilder();
            var inQuotes = false;

            for (var i = 0; i < csv.Length; i++)
            {
                var c = csv[i];

                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < csv.Length && csv[i + 1] == '"') { field.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else field.Append(c);
                    continue;
                }

                switch (c)
                {
                    case '"': inQuotes = true; break;
                    case ',': row.Add(field.ToString()); field.Clear(); break;
                    case '\r': break;
                    case '\n':
                        row.Add(field.ToString()); field.Clear();
                        rows.Add(row); row = new List<string>();
                        break;
                    default: field.Append(c); break;
                }
            }

            if (field.Length > 0 || row.Count > 0)
            {
                row.Add(field.ToString());
                rows.Add(row);
            }

            return rows;
        }
    }
}
