using UnityEngine;

public class NoiseDebugDrawer : MonoBehaviour
{
    public bool enabledDebug = true;
    public Color noiseColor = new Color(1f, 1f, 0f, 0.7f);

    void Update()
    {
        if (!enabledDebug) return;
        NoiseSystem.Cleanup();
    }

    void OnDrawGizmos()
    {
        if (!enabledDebug) return;

        Gizmos.color = noiseColor;
        foreach (var n in NoiseSystem.DebugNoises)
            Gizmos.DrawWireSphere(n.position, n.radius);
    }
}
