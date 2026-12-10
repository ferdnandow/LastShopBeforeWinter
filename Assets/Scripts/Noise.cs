using System;

public enum NoiseLevel { Low, Medium, High }

// Central place for noise. Items and cans call Noise.Make(...),
// and the zombie spawner listens to OnNoise to bring zombies faster.
public static class Noise
{
    public static event Action<NoiseLevel> OnNoise;

    public static void Make(NoiseLevel level)
    {
        OnNoise?.Invoke(level);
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
}
