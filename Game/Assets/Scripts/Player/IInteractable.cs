namespace Lunina.Player
{
    /// <summary>Something the player can use with the interact button (loot, doors, vault).</summary>
    public interface IInteractable
    {
        /// <summary>Short verb phrase for the HUD, e.g. "Take gold".</summary>
        string Prompt { get; }
        bool CanInteract(Interactor interactor);
        void Interact(Interactor interactor);
    }

    /// <summary>
    /// Interactables that need the button held (e.g. cracking a vault). The Interactor accumulates
    /// time while held and calls <see cref="IInteractable.Interact"/> once HoldSeconds is reached.
    /// </summary>
    public interface IHoldInteractable : IInteractable
    {
        float HoldSeconds { get; }
        /// <summary>Called every frame while held with progress 0..1 (make noise, play sfx...).</summary>
        void OnHoldProgress(Interactor interactor, float progress);
        void OnHoldCancelled(Interactor interactor);
    }
}
