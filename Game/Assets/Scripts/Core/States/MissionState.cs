using System.Collections;
using Lunina.Audio;
using UnityEngine;

namespace Lunina.Core.States
{
    /// <summary>
    /// A playable mission: loads its scene, fades in, then waits for the mission to be completed
    /// or for the player to be defeated. Subclasses only declare data (scene, ids, intro dialogue).
    /// </summary>
    public abstract class MissionState : GameState
    {
        private const string ProgressKey = "Lunina.Chapter";
        public static int Unlocked => Mathf.Clamp(PlayerPrefs.GetInt(ProgressKey, 1), 1, 10);

        protected MissionState(GameManager manager) : base(manager) { }

        protected abstract string SceneName { get; }
        protected abstract MissionId Mission { get; }
        protected abstract GameStateId NextState { get; }
        /// <summary>Chapter number and name shown on the title card as the level appears.</summary>
        public abstract int Chapter { get; }
        public abstract string Title { get; }

        protected virtual float FadeInDuration => 0.6f;

        /// <summary>Narrative context played once the scene is visible (empty = none).</summary>
        protected virtual string IntroSequence => string.Empty;

        // Keep only the most recent clue while an intro or a guard is speaking.
        // Each chapter gets a new state, so stale clues cannot follow the player.
        private string _pendingClue;

        public static void Note(string context)
        {
            if (GameManager.Instance?.Current is MissionState mission)
                mission._pendingClue = context;
        }

        public override void Tick(float deltaTime)
        {
            if (_pendingClue == null || deltaTime <= 0f || Manager.Dialogue.IsBusy) return;
            var lines = Manager.GetNarrative(_pendingClue);
            _pendingClue = null;
            if (lines.Count > 0) Lunina.Dialogue.DialogueSystem.Say(lines[0]);
        }

        public override IEnumerator Enter()
        {
            EventBus.Subscribe<MissionCompletedEvent>(OnMissionCompleted);
            EventBus.Subscribe<PlayerDefeatedEvent>(OnPlayerDefeated);

            if (Id == GameStateId.Stairs) Manager.StairCoins = 0;
            yield return Manager.LoadScene(SceneName);
            if (Chapter > Unlocked)
            {
                PlayerPrefs.SetInt(ProgressKey, Chapter);
                PlayerPrefs.Save();
            }
            Time.timeScale = 1f; // world wakes up as the fade-in starts
            Manager.Audio.Play(Sfx.StartLevel);
            Manager.Audio.PlayMissionAudio(Chapter);
            Manager.Hud.ShowTitle($"ГЛАВА {Chapter}", Title);
            yield return Manager.Fader.FadeIn(FadeInDuration);

            if (!string.IsNullOrEmpty(IntroSequence))
                Manager.Dialogue.PlaySequence(Manager.GetNarrative(IntroSequence));
        }

        public override IEnumerator Exit()
        {
            EventBus.Unsubscribe<MissionCompletedEvent>(OnMissionCompleted);
            EventBus.Unsubscribe<PlayerDefeatedEvent>(OnPlayerDefeated);
            yield break;
        }

        private void OnMissionCompleted(MissionCompletedEvent evt)
        {
            if (evt.Mission != Mission) return;
            if (Id == GameStateId.Stairs) Manager.SaveLine();
            Manager.ChangeState(NextState);
        }

        private void OnPlayerDefeated(PlayerDefeatedEvent evt)
        {
            if (Id == GameStateId.Stairs)
            {
                Time.timeScale = 0f;
                Manager.Dialogue.Clear();
                Manager.Audio.Play(Sfx.PlayerHurt);
                Manager.Fader.CutToBlack();
                Manager.ForceReloadNextScene = true;
                Manager.ChangeState(Id);
                return;
            }
            Manager.RetryState = Id;
            Manager.LastDefeatCause = evt.Cause;
            Manager.ChangeState(GameStateId.GameOver);
        }
    }

    public sealed class BankHeistState : MissionState
    {
        public BankHeistState(GameManager m) : base(m) { }
        public override GameStateId Id => GameStateId.BankHeist;
        protected override string SceneName => SceneNames.BankHeist;
        protected override MissionId Mission => MissionId.BankHeist;
        protected override GameStateId NextState => GameStateId.BankToAlleys;
        public override int Chapter => 1;
        public override string Title => "ОГРАБЛЕНИЕ";
        protected override string IntroSequence => "seq_heist_intro";
    }

    /// <summary>Intermediate level: rainy back alleys between the bank and the getaway van (stealth, searchlights).</summary>
    public sealed class AlleysState : MissionState
    {
        public AlleysState(GameManager m) : base(m) { }
        public override GameStateId Id => GameStateId.Alleys;
        protected override string SceneName => SceneNames.Alleys;
        protected override MissionId Mission => MissionId.Alleys;
        protected override GameStateId NextState => GameStateId.HeistToDungeon;
        public override int Chapter => 2;
        public override string Title => "ПОДВОРОТНИ";
        protected override float FadeInDuration => 1f;
        protected override string IntroSequence => "seq_alley_intro";
    }

    public sealed class DungeonState : MissionState
    {
        public DungeonState(GameManager m) : base(m) { }
        public override GameStateId Id => GameStateId.Dungeon;
        protected override string SceneName => SceneNames.Dungeon;
        protected override MissionId Mission => MissionId.Dungeon;
        protected override GameStateId NextState => GameStateId.DungeonToStairs;
        public override int Chapter => 3;
        public override string Title => "ПОДЗЕМЕЛЬЕ";
        // Slow fade: eyes adjusting to the dark after the abrupt cut.
        protected override float FadeInDuration => 3f;
    }

    /// <summary>Intermediate level: the whispering staircase, a vertical platforming climb before the boss.</summary>
    public sealed class StairsState : MissionState
    {
        private readonly bool _retry;
        public StairsState(GameManager m) : base(m) { _retry = m.ForceReloadNextScene; }
        public override GameStateId Id => GameStateId.Stairs;
        protected override string SceneName => SceneNames.Stairs;
        protected override MissionId Mission => MissionId.Stairs;
        protected override GameStateId NextState => GameStateId.StairsToMountain;
        public override int Chapter => 4;
        public override string Title => "ШЕПЧУЩАЯ ЛЕСТНИЦА";
        protected override float FadeInDuration => _retry ? .3f : 1.2f;
        protected override string IntroSequence => _retry ? string.Empty : "seq_stairs_intro";
    }

    public sealed class CourtyardsState : MissionState
    {
        public CourtyardsState(GameManager m) : base(m) { }
        public override GameStateId Id => GameStateId.Courtyards;
        protected override string SceneName => SceneNames.Courtyards;
        protected override MissionId Mission => MissionId.Courtyards;
        protected override GameStateId NextState => GameStateId.ServiceStreet;
        public override int Chapter => 6;
        public override string Title => "ДВОРЫ ПОСЛЕ ЗАКРЫТИЯ";
        protected override string IntroSequence => "seq_yard";
    }

    public sealed class StreetState : MissionState
    {
        public StreetState(GameManager m) : base(m) { }
        public override GameStateId Id => GameStateId.ServiceStreet;
        protected override string SceneName => SceneNames.ServiceStreet;
        protected override MissionId Mission => MissionId.ServiceStreet;
        protected override GameStateId NextState => GameStateId.HiddenRoom;
        public override int Chapter => 7;
        public override string Title => "СЛУЖЕБНАЯ УЛИЦА";
        protected override string IntroSequence => "seq_gate";
    }

    public sealed class BankReturnState : MissionState
    {
        public BankReturnState(GameManager m) : base(m) { }
        public override GameStateId Id => GameStateId.HiddenRoom;
        protected override string SceneName => SceneNames.HiddenRoom;
        protected override MissionId Mission => MissionId.HiddenRoom;
        protected override GameStateId NextState => GameStateId.Reflection;
        public override int Chapter => 8;
        public override string Title => "КОМНАТА ЗА ПЛАНОМ";
        protected override string IntroSequence => "seq_plans";
    }

    public sealed class LowerArchiveState : MissionState
    {
        public LowerArchiveState(GameManager m) : base(m) { }
        public override GameStateId Id => GameStateId.LowerArchive;
        protected override string SceneName => SceneNames.LowerArchive;
        protected override MissionId Mission => MissionId.LowerArchive;
        protected override GameStateId NextState => GameStateId.LastShift;
        public override int Chapter => 9;
        public override string Title => "НИЖНИЙ АРХИВ";
    }

    public sealed class LastShiftState : MissionState
    {
        public LastShiftState(GameManager m) : base(m) { }
        public override GameStateId Id => GameStateId.LastShift;
        protected override string SceneName => SceneNames.LastShift;
        protected override MissionId Mission => MissionId.LastShift;
        protected override GameStateId NextState => GameStateId.Ending;
        public override int Chapter => 10;
        public override string Title => "ПОСЛЕДНЯЯ СМЕНА";
    }

    public sealed class BossFightState : MissionState
    {
        public BossFightState(GameManager m) : base(m) { }
        public override GameStateId Id => GameStateId.BossFight;
        protected override string SceneName => SceneNames.MountOlympus;
        protected override MissionId Mission => MissionId.MountOlympus;
        protected override GameStateId NextState => GameStateId.Victory;
        public override int Chapter => 5;
        public override string Title => "ОЛИМП";
        protected override float FadeInDuration => 1.5f;
    }
}
