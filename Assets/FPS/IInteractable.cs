using UnityEngine;

/// <summary>
/// Implement this interface on any world object the player can interact with.
/// FPSInteractor performs a raycast and calls Interact() when the player presses [E].
/// </summary>
public interface IInteractable
{
    /// <summary>Short label shown on the world-space tag and the HUD prompt.</summary>
    string InteractLabel { get; }

    /// <summary>Called once when the player presses the interact key.</summary>
    void Interact(FPSInteractor interactor);

    /// <summary>
    /// Optional: return false to disable interaction (e.g. locked door).
    /// The prompt will still appear but will look greyed-out.
    /// </summary>
    bool CanInteract(FPSInteractor interactor);
}
