using System;
using UnityEngine;

/// <summary>
/// Plain data container for the cell simulation grid. Holds per-cell liquid and
/// temperature values in flat arrays indexed <c>y * Width + x</c> (cell (0,0) is the
/// bottom-left / floor cell), plus internal scratch buffers so <see cref="CellSimulation"/>
/// can double-buffer its spread/diffusion passes without allocating on every step.
/// Not a MonoBehaviour — just data with bounds-checked accessors.
/// </summary>
public class SimGrid
{
    /// <summary>Grid width in cells.</summary>
    public int Width { get; }

    /// <summary>Grid height in cells.</summary>
    public int Height { get; }

    private float[] liquid;
    private float[] liquidNext;
    private float[] temperature;
    private float[] temperatureNext;

    /// <summary>Allocates all buffers up front for the given dimensions (min 1x1).</summary>
    public SimGrid(int width, int height)
    {
        Width = Mathf.Max(1, width);
        Height = Mathf.Max(1, height);

        int cellCount = Width * Height;
        liquid = new float[cellCount];
        liquidNext = new float[cellCount];
        temperature = new float[cellCount];
        temperatureNext = new float[cellCount];
    }

    /// <summary>True if (x, y) lies within the grid bounds.</summary>
    public bool InBounds(int x, int y)
    {
        return x >= 0 && x < Width && y >= 0 && y < Height;
    }

    /// <summary>Liquid amount at (x, y). Returns 0 if out of bounds.</summary>
    public float GetLiquid(int x, int y)
    {
        return InBounds(x, y) ? liquid[Index(x, y)] : 0f;
    }

    /// <summary>Sets the liquid amount at (x, y). No-op if out of bounds.</summary>
    public void SetLiquid(int x, int y, float value)
    {
        if (!InBounds(x, y)) return;
        liquid[Index(x, y)] = value;
    }

    /// <summary>Temperature at (x, y). Returns 0 if out of bounds.</summary>
    public float GetTemp(int x, int y)
    {
        return InBounds(x, y) ? temperature[Index(x, y)] : 0f;
    }

    /// <summary>Sets the temperature at (x, y). No-op if out of bounds.</summary>
    public void SetTemp(int x, int y, float value)
    {
        if (!InBounds(x, y)) return;
        temperature[Index(x, y)] = value;
    }

    /// <summary>
    /// Writes into the liquid scratch buffer (not visible via <see cref="GetLiquid"/> until
    /// <see cref="SwapLiquidBuffers"/>). Lets a stepper compute an unbiased pass that reads
    /// only current-buffer values while writing next-buffer values. No-op if out of bounds.
    /// </summary>
    public void SetNextLiquid(int x, int y, float value)
    {
        if (!InBounds(x, y)) return;
        liquidNext[Index(x, y)] = value;
    }

    /// <summary>
    /// Writes into the temperature scratch buffer (not visible via <see cref="GetTemp"/> until
    /// <see cref="SwapTempBuffers"/>). No-op if out of bounds.
    /// </summary>
    public void SetNextTemp(int x, int y, float value)
    {
        if (!InBounds(x, y)) return;
        temperatureNext[Index(x, y)] = value;
    }

    /// <summary>Publishes the liquid scratch buffer as the current buffer (zero-allocation reference swap).</summary>
    public void SwapLiquidBuffers()
    {
        var swap = liquid;
        liquid = liquidNext;
        liquidNext = swap;
    }

    /// <summary>Publishes the temperature scratch buffer as the current buffer (zero-allocation reference swap).</summary>
    public void SwapTempBuffers()
    {
        var swap = temperature;
        temperature = temperatureNext;
        temperatureNext = swap;
    }

    /// <summary>Zeroes all liquid and temperature values, including scratch buffers.</summary>
    public void Clear()
    {
        Array.Clear(liquid, 0, liquid.Length);
        Array.Clear(liquidNext, 0, liquidNext.Length);
        Array.Clear(temperature, 0, temperature.Length);
        Array.Clear(temperatureNext, 0, temperatureNext.Length);
    }

    private int Index(int x, int y)
    {
        return y * Width + x;
    }
}
