using System.Linq;
using Lunina.Dialogue;
using NUnit.Framework;
using UnityEngine;

namespace Lunina.Tests
{
    public sealed class DialogueTests
    {
        [Test]
        public void StoryLines_HaveMatchingShotsAndSignals()
        {
            var db = Resources.Load<DialogueDatabase>("Dialogue/narrative");
            Assert.NotNull(db);
            var expected = new[] { ("seq_prologue", 7), ("seq_alley", 2), ("seq_wake", 6), ("seq_stairs", 2),
                ("seq_ascend", 5), ("seq_ascend_public", 1), ("beat_vault", 1), ("beat_bag", 1),
                ("beat_key", 1), ("beat_anchor", 1), ("beat_return", 1), ("beat_connected", 1),
                ("seq_victory", 6), ("beat_clock", 1), ("beat_lift", 1), ("seq_plans", 4), ("seq_water", 5) };
            foreach (var (context, count) in expected)
                Assert.AreEqual(count, db.Entries.Count(e => e.Context == context && !string.IsNullOrEmpty(e.Text)), context);
            Assert.AreEqual(db.Entries.Count, db.Entries.Select(e => e.Id).Distinct().Count());
            var dial = Resources.Load<AudioClip>("Audio/Dial");
            var connected = Resources.Load<AudioClip>("Audio/Connected");
            Assert.NotNull(dial);
            Assert.NotNull(connected);
            Assert.Greater(connected.length, dial.length);
        }

        private const string Csv =
            "id,context,speaker,text,min_alert,max_alert,weight,cooldown,duration,audio\n" +
            "# comment row, ignored\n" +
            "a,patrol,KEEPER,\"Hello, \"\"thief\"\"\",0,0.3,1,0,1.5,\n" +
            "b,patrol,KEEPER,Calm line two,0,0.3,1,0,,\n" +
            "c,patrol,KEEPER,Angry line,0.6,1,1,0,,\n" +
            "d,chase,KEEPER,\"Multi\nline\",0,1,1,100,,voice_d\n";

        [Test]
        public void Csv_ParsesQuotesCommentsNewlinesAndInvariantNumbers()
        {
            var entries = DialogueParser.Parse(Csv, "test");

            Assert.AreEqual(4, entries.Count);
            Assert.AreEqual("Hello, \"thief\"", entries[0].Text);
            Assert.AreEqual(0.3f, entries[0].MaxAlert, 1e-5f);
            Assert.AreEqual(1.5f, entries[0].Duration, 1e-5f);
            Assert.AreEqual("Multi\nline", entries[3].Text);
            Assert.AreEqual("voice_d", entries[3].AudioName);
        }

        [Test]
        public void Json_ParsesSameFields()
        {
            var entries = DialogueParser.Parse("{\"entries\":[{\"id\":\"j\",\"context\":\"idle\",\"text\":\"hi\",\"max_alert\":0.5}]}");
            Assert.AreEqual(1, entries.Count);
            Assert.AreEqual("idle", entries[0].Context);
            Assert.AreEqual(0.5f, entries[0].MaxAlert, 1e-5f);
        }

        [Test]
        public void Selector_RespectsAlertBands()
        {
            var selector = new DialogueSelector(MakeDb());

            for (var i = 0; i < 20; i++)
            {
                Assert.IsTrue(selector.TrySelect("patrol", 0.1f, out var calm));
                Assert.AreNotEqual("c", calm.Id, "angry line must not play at low alert");
            }

            Assert.IsTrue(selector.TrySelect("patrol", 0.9f, out var angry));
            Assert.AreEqual("c", angry.Id);
        }

        [Test]
        public void Selector_NeverRepeatsBackToBack_WhenAlternativesExist()
        {
            var selector = new DialogueSelector(MakeDb());
            selector.TrySelect("patrol", 0.1f, out var previous);
            for (var i = 0; i < 20; i++)
            {
                selector.TrySelect("patrol", 0.1f, out var next);
                Assert.AreNotEqual(previous.Id, next.Id);
                previous = next;
            }
        }

        [Test]
        public void Selector_HonoursCooldown()
        {
            var selector = new DialogueSelector(MakeDb());
            Assert.IsTrue(selector.TrySelect("chase", 1f, out _));
            Assert.IsFalse(selector.TrySelect("chase", 1f, out _), "only line is on a 100 s cooldown");
        }

        [Test]
        public void Template_SubstitutesGlobalsAndOverrides()
        {
            Assert.AreEqual("Привет, Лу", DialogueTemplate.Apply("Привет, {player}"));
            var vars = new System.Collections.Generic.Dictionary<string, string> { { "player", "you" } };
            Assert.AreEqual("Hi you, {unknown}", DialogueTemplate.Apply("Hi {player}, {unknown}", vars));
        }

        private static DialogueDatabase MakeDb()
        {
            var db = ScriptableObject.CreateInstance<DialogueDatabase>();
            db.ReplaceEntries(DialogueParser.Parse(Csv, "test").ToList());
            return db;
        }
    }
}
