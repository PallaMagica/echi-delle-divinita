using UnityEngine;

/// <summary>
/// Seeded two-dimensional improved Perlin gradient noise.
/// Integer lattice coordinates keep the result stable across streamed chunks.
/// </summary>
public static class ImprovedPerlinNoise
{
    /// <summary>Returns gradient noise in the approximate range [-1, 1].</summary>
    public static float Sample(int worldX, int worldY, int period, int seed)
    {
        period = Mathf.Max(1, period);
        var cellX = FloorDivide(worldX, period);
        var cellY = FloorDivide(worldY, period);
        var localX = (float)(worldX - (long)cellX * period) / period;
        var localY = (float)(worldY - (long)cellY * period) / period;
        var u = Fade(localX);
        var v = Fade(localY);

        var south = Mathf.Lerp(GradientDot(cellX, cellY, localX, localY, seed),
            GradientDot(cellX + 1, cellY, localX - 1f, localY, seed), u);
        var north = Mathf.Lerp(GradientDot(cellX, cellY + 1, localX, localY - 1f, seed),
            GradientDot(cellX + 1, cellY + 1, localX - 1f, localY - 1f, seed), u);
        return Mathf.Lerp(south, north, v);
    }

    /// <summary>Normalised fractal Perlin noise in [0, 1].</summary>
    public static float Fractal01(int worldX, int worldY, int basePeriod, int octaves, int seed,
        float persistence = .5f)
    {
        var total = 0f;
        var amplitude = 1f;
        var amplitudeSum = 0f;
        for (var octave = 0; octave < octaves; octave++)
        {
            var period = Mathf.Max(1, basePeriod >> octave);
            total += Sample(worldX, worldY, period, seed + octave * 7919) * amplitude;
            amplitudeSum += amplitude;
            amplitude *= persistence;
        }

        return Mathf.Clamp01(total / amplitudeSum * .5f + .5f);
    }

    private static float GradientDot(int latticeX, int latticeY, float offsetX, float offsetY, int seed)
    {
        switch (Hash(latticeX, latticeY, seed) & 7u)
        {
            case 0: return offsetX;
            case 1: return -offsetX;
            case 2: return offsetY;
            case 3: return -offsetY;
            case 4: return (offsetX + offsetY) * .70710678f;
            case 5: return (-offsetX + offsetY) * .70710678f;
            case 6: return (offsetX - offsetY) * .70710678f;
            default: return (-offsetX - offsetY) * .70710678f;
        }
    }

    // Ken Perlin's improved quintic interpolation: zero first and second derivatives at lattice edges.
    private static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);

    private static int FloorDivide(int value, int divisor)
    {
        var quotient = value / divisor;
        return value % divisor < 0 ? quotient - 1 : quotient;
    }

    private static uint Hash(int x, int y, int seed)
    {
        unchecked
        {
            var value = (uint)seed ^ (uint)x * 0x9E3779B9u ^ (uint)y * 0x85EBCA6Bu;
            value ^= value >> 16;
            value *= 0x7FEB352Du;
            value ^= value >> 15;
            value *= 0x846CA68Bu;
            return value ^ value >> 16;
        }
    }
}
