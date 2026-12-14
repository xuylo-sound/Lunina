using System.Collections.Generic;
using UnityEngine;

namespace Lunina.Dialogue
{
    /// <summary>
    /// Rule-based, fully offline line picker. Given a context tag and the speaker's alert level it:
    ///   1. keeps entries whose Context matches and whose [MinAlert, MaxAlert] band contains the alert,
    ///   2. drops entries still on cooldown and the line said last (no immediate repeats),
    ///   3. picks one at random, weighted by Weight.
    /// One selector per speaker, so cooldowns are tracked per NPC.
    /// </summary>
    public sealed class DialogueSelector
    {
        private readonly DialogueDatabase _database;
        private readonly Dictionary<string, float> _lastPlayedAt = new Dictionary<string, float>();
        private readonly List<DialogueEntry> _candidates = new List<DialogueEntry>();
        private string _lastId;

        public DialogueSelector(DialogueDatabase database)
        {
            _database = database;
        }

        public bool TrySelect(string context, float alert, out DialogueEntry selected)
        {
            selected = null;
            if (_database == null || string.IsNullOrEmpty(context)) return false;

            var now = Time.time;
            var totalWeight = 0f;
            _candidates.Clear();

            foreach (var entry in _database.Entries)
            {
                if (!entry.Matches(context, alert) || entry.Weight <= 0f) continue;
                if (_lastPlayedAt.TryGetValue(entry.Id, out var t) && now - t < entry.Cooldown) continue;
                _candidates.Add(entry);
                totalWeight += entry.Weight;
            }

            // Avoid saying the same thing twice in a row if there is any alternative.
            if (_candidates.Count > 1)
            {
                var idx = _candidates.FindIndex(e => e.Id == _lastId);
                if (idx >= 0)
                {
                    totalWeight -= _candidates[idx].Weight;
                    _candidates.RemoveAt(idx);
                }
            }

            if (_candidates.Count == 0) return false;

            var roll = Random.value * totalWeight;
            foreach (var c in _candidates)
            {
                roll -= c.Weight;
                if (roll > 0f) continue;
                selected = c;
                break;
            }

            selected ??= _candidates[_candidates.Count - 1];
            _lastPlayedAt[selected.Id] = now;
            _lastId = selected.Id;
            return true;
        }
    }
}
