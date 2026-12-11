using System;
using UnityEngine;

public enum NoiseLevel { Low, Medium, High }

// Central place for noise. Items and cans call Noise.Make(...).
// The zombie spawner listens to OnNoise to bring zombies faster (CA1),
// and every zombie listens to OnNoiseAt to walk to where the noise was.
public static class Noise
{
    public static event Action<NoiseLevel> OnNoise;
    public static event Action<NoiseLevel, Vector3> OnNoiseAt;

    public static void Make(NoiseLevel level, Vector3 position)
    {
        OnNoise?.Invoke(level);
        OnNoiseAt?.Invoke(level, position);
    }

    // Seconds removed from the zombie spawn timer (CA1 values)
    public static float SecondsFor(NoiseLevel level)
    {
        switch (level)
        {
            case NoiseLevel.Low: return 1f;
            case NoiseLevel.Medium: return 3f;
            default: return 5f;
        }
    }

    // How far away (in tiles) a zombie can hear it
    public static float HearingRange(NoiseLevel level)
    {
        switch (level)
        {
            case NoiseLevel.Low: return 4f;
            case NoiseLevel.Medium: return 7f;
            default: return 10f;   // was 16 (bigger than the screen): lowered after playtest
        }
    }
}
