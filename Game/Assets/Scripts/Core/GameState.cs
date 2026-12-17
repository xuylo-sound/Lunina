using System.Collections;

namespace Lunina.Core
{
    public enum GameStateId
    {
        None,
        MainMenu,
        BankHeist,
        BankToAlleys,     // quick fade: out through the service door into the rain
        Alleys,
        HeistToDungeon,   // the van door slams: abrupt cut to black, "awakening" subtitles
        Dungeon,
        DungeonToStairs,
        Stairs,
        StairsToMountain,
        BossFight,
        GameOver,
        Victory,
        Courtyards,
        ServiceStreet,
        HiddenRoom,
        Reflection,
        LowerArchive,
        LastShift,
        Ending
    }

    /// <summary>
    /// Base class for a top-level game state (State pattern). GameManager owns exactly one active state.
    /// Enter/Exit are coroutines so a state can fade, load scenes or wait on dialogue before it is "live".
    /// States never call each other directly; they ask the manager to change state by id.
    /// </summary>
    public abstract class GameState
    {
        protected readonly GameManager Manager;

        protected GameState(GameManager manager)
        {
            Manager = manager;
        }

        public abstract GameStateId Id { get; }

        /// <summary>Runs once when the state becomes active. Load scenes, fade in, subscribe to events.</summary>
        public virtual IEnumerator Enter() { yield break; }

        /// <summary>Called every frame while active (after Enter has completed).</summary>
        public virtual void Tick(float deltaTime) { }

        /// <summary>Runs once before the next state's Enter. Unsubscribe here.</summary>
        public virtual IEnumerator Exit() { yield break; }
    }
}
