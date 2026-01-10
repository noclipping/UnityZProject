using UnityEngine;

/// <summary>
/// Interface for components that can save and load their state.
/// Implement this on any component that needs to persist across save/load.
/// </summary>
public interface ISaveable
{
    /// <summary>
    /// Returns a unique identifier for this saveable object.
    /// Used to match save data with the correct object on load.
    /// </summary>
    string GetSaveID();

    /// <summary>
    /// Saves the current state of this object.
    /// Returns a serializable data structure containing the state.
    /// </summary>
    object SaveState();

    /// <summary>
    /// Loads the saved state into this object.
    /// </summary>
    /// <param name="state">The saved state data (deserialized from JSON)</param>
    void LoadState(object state);
}


