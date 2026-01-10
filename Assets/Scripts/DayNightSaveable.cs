using UnityEngine;

/// <summary>
/// Component that handles saving and loading day/night cycle state.
/// Attach this to the GameObject with DayNightCycle component.
/// </summary>
[RequireComponent(typeof(DayNightCycle))]
public class DayNightSaveable : MonoBehaviour, ISaveable
{
    private DayNightCycle dayNightCycle;

    void Awake()
    {
        dayNightCycle = GetComponent<DayNightCycle>();
    }

    public string GetSaveID()
    {
        return "DayNight_Main";
    }

    public object SaveState()
    {
        // Access private field via reflection or add public getter to DayNightCycle
        // For now, we'll need to add a public property to DayNightCycle
        return new DayNightSaveData
        {
            currentTime = dayNightCycle.GetCurrentTime(), // Need to add this method
            currentPhase = dayNightCycle.currentPhase
        };
    }

    public void LoadState(object state)
    {
        if (!(state is DayNightSaveData saveData))
            return;

        // Restore day/night cycle time and phase
        dayNightCycle.SetTime(saveData.currentTime, saveData.currentPhase);
    }
}


