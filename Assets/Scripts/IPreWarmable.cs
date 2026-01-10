using System.Collections;

/// <summary>
/// Interface for objects that need custom pre-warming during scene loading.
/// Implement this on any MonoBehaviour that requires special initialization.
/// </summary>
public interface IPreWarmable
{
    /// <summary>
    /// Pre-warms this object. Should activate, initialize, then optionally deactivate.
    /// </summary>
    /// <returns>Coroutine enumerator for async pre-warming</returns>
    IEnumerator PreWarm();
}




