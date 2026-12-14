using System.Collections.Generic;
using UnityEngine;

namespace Lunina.Dialogue
{
    /// <summary>
    /// A bank of dialogue entries for one speaker or narrative. Normally generated from
    /// source/dialogue/*.csv by Lunina > Import Dialogue, but it can also parse a CSV/JSON
    /// TextAsset at runtime (handy for quick iteration without re-importing).
    /// </summary>
    [CreateAssetMenu(menuName = "Lunina/Dialogue Database", fileName = "DialogueDatabase")]
    public sealed class DialogueDatabase : ScriptableObject
    {
        [SerializeField] private List<DialogueEntry> entries = new List<DialogueEntry>();

        [Tooltip("Optional. If set and Entries is empty, this CSV/JSON is parsed on first access.")]
        [SerializeField] private TextAsset runtimeSource;

        private bool _runtimeParsed;

        public IReadOnlyList<DialogueEntry> Entries
        {
            get
            {
                if (entries.Count == 0 && runtimeSource != null && !_runtimeParsed)
                {
                    _runtimeParsed = true;
                    entries.AddRange(DialogueParser.Parse(runtimeSource.text, runtimeSource.name));
                }
                return entries;
            }
        }

        /// <summary>Used by the editor importer.</summary>
        public void ReplaceEntries(IEnumerable<DialogueEntry> newEntries)
        {
            entries.Clear();
            entries.AddRange(newEntries);
        }
    }
}
