using System;
using System.Collections.Generic;
using UnityEngine;

public static class NoiseSystem
{
    public static event Action<Vector3, float, Transform> OnNoise;

    // DEBUG ONLY
    public struct NoiseEvent
    {
        public Vector3 position;
        public float radius;
        public float expireTime;
    }

    public static readonly List<NoiseEvent> DebugNoises = new List<NoiseEvent>();

    public static void Emit(Vector3 position, float radius, Transform source, float debugDuration = 0.25f)
    {
        if (OnNoise != null)
            OnNoise(position, radius, source);

        DebugNoises.Add(new NoiseEvent
        {
            position = position,
            radius = radius,
            expireTime = Time.time + debugDuration
        });
    }

    public static void Cleanup()
    {
        for (int i = DebugNoises.Count - 1; i >= 0; i--)
        {
            if (Time.time > DebugNoises[i].expireTime)
                DebugNoises.RemoveAt(i);
        }
    }
}
