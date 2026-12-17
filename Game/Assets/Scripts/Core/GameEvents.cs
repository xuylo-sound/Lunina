using UnityEngine;

namespace Lunina.Core
{
    public enum MissionId { BankHeist, Alleys, Dungeon, Stairs, MountOlympus, Courtyards, ServiceStreet, HiddenRoom, LowerArchive, LastShift }

    /// <summary>Raised when a mission's win condition is met (exit reached, boss killed...).</summary>
    public struct MissionCompletedEvent
    {
        public MissionId Mission;
    }

    /// <summary>Raised when the player dies or is caught. GameManager routes it to GameOver.</summary>
    public struct PlayerDefeatedEvent
    {
        public string Cause;
    }

    public struct GameStateChangedEvent
    {
        public GameStateId From;
        public GameStateId To;
    }

    /// <summary>A sound the player made; enemies within Radius may hear it.</summary>
    public struct NoiseEvent
    {
        public bool IsLure, IsBark;
        public Vector2 Position;
        public float Radius;
    }

    public struct CollectibleCollectedEvent
    {
        public string ItemName;
        public int Value;
    }

    public struct ObjectiveProgressEvent
    {
        public string Label;
        public int Current;
        public int Required;
    }

    /// <summary>Text for the "[E] Do thing" HUD prompt. Null/empty hides it. Progress in [0,1], or negative for none.</summary>
    public struct InteractionPromptEvent
    {
        public string Text;
        public float Progress;
    }

    public struct PlayerHealthChangedEvent
    {
        public int Current;
        public int Max;
    }

    public struct CameraShakeEvent
    {
        public float Amplitude;
        public float Duration;
    }
}
