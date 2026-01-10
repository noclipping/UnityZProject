using System.Collections;
using UnityEngine;

/// <summary>
/// Example implementation of IPreWarmable.
/// Copy this pattern for any new objects that need custom pre-warming.
/// </summary>
public class PreWarmExample : MonoBehaviour, IPreWarmable
{
    [Header("Pre-warming")]
    [Tooltip("Objects to activate during pre-warming")]
    public GameObject[] objectsToPreWarm;

    /// <summary>
    /// Pre-warms this object by activating it briefly, then deactivating.
    /// This initializes shaders, materials, and other Unity systems.
    /// </summary>
    public IEnumerator PreWarm()
    {
        // Activate all objects that need pre-warming
        bool[] wasActive = new bool[objectsToPreWarm.Length];
        for (int i = 0; i < objectsToPreWarm.Length; i++)
        {
            if (objectsToPreWarm[i] != null)
            {
                wasActive[i] = objectsToPreWarm[i].activeSelf;
                objectsToPreWarm[i].SetActive(true);
            }
        }

        // Wait a frame for Unity to initialize everything
        yield return null;

        // Restore original active state
        for (int i = 0; i < objectsToPreWarm.Length; i++)
        {
            if (objectsToPreWarm[i] != null && !wasActive[i])
            {
                objectsToPreWarm[i].SetActive(false);
            }
        }
    }
}




