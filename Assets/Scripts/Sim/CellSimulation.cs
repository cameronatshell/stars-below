using UnityEngine;

/// <summary>
/// Tick-driven 2D cellular simulation demonstrating liquid flow (gravity + settling)
/// and heat diffusion on a bounded <see cref="SimGrid"/>. Advances exclusively through
/// <see cref="TickDirector"/>'s discrete tick economy via <see cref="ITickable"/>, never
/// per-frame, and visualizes its own state with gizmos so behavior is observable without
/// any renderer setup. Cell (0,0) is the bottom-left / floor cell.
/// </summary>
public class CellSimulation : MonoBehaviour, ITickable
{
    [Header("Grid")]
    [Tooltip("Grid width in cells.")]
    [SerializeField] private int width = 32;

    [Tooltip("Grid height in cells.")]
    [SerializeField] private int height = 24;

    [Tooltip("World-space size of one cell, used for gizmo drawing.")]
    [SerializeField] private float cellSize = 0.25f;

    [Header("Liquid")]
    [Tooltip("Maximum liquid a cell can receive from above before it must spread or back up.")]
    [SerializeField] private float maxLiquidPerCell = 1f;

    [Tooltip("Fraction of the liquid difference between horizontal neighbors equalized per step (0..1).")]
    [SerializeField] private float spreadRate = 0.25f;

    [Header("Heat")]
    [Tooltip("Fraction each cell moves toward its in-bounds 4-neighbor average per step. Keep in 0..0.25 for stability.")]
    [SerializeField] private float diffusionRate = 0.2f;

    [Tooltip("Temperature cells slowly relax toward, simulating ambient heat loss to the environment.")]
    [SerializeField] private float ambientTemperature = 20f;

    [Tooltip("Fraction each cell relaxes toward ambientTemperature per step.")]
    [SerializeField] private float ambientLossRate = 0.01f;

    [Header("Seeding")]
    [Tooltip("If true, seeds an initial liquid + heat blob on Awake so the sim visibly does something.")]
    [SerializeField] private bool seedInitialBlob = true;

    [Tooltip("Radius (in cells) of the initial seed blob.")]
    [SerializeField] private int seedRadius = 3;

    /// <summary>The simulation's backing grid. Null until Awake has run.</summary>
    public SimGrid Grid { get; private set; }

    void Awake()
    {
        Grid = new SimGrid(width, height);
        if (seedInitialBlob) SeedBlob();
    }

    void OnEnable()
    {
        TickDirector.Instance?.Register(this);
    }

    void OnDisable()
    {
        TickDirector.Instance?.Unregister(this);
    }

    /// <summary>Adds liquid at (x, y), clamped so the cell never goes negative. No-op if out of bounds.</summary>
    public void AddLiquid(int x, int y, float amount)
    {
        if (Grid == null || !Grid.InBounds(x, y)) return;
        Grid.SetLiquid(x, y, Mathf.Max(0f, Grid.GetLiquid(x, y) + amount));
    }

    /// <summary>Adds heat at (x, y). No-op if out of bounds.</summary>
    public void AddHeat(int x, int y, float amount)
    {
        if (Grid == null || !Grid.InBounds(x, y)) return;
        Grid.SetTemp(x, y, Grid.GetTemp(x, y) + amount);
    }

    /// <summary>Runs <paramref name="ticks"/> simulation steps in place, driven by the tick economy.</summary>
    public void OnTick(int ticks)
    {
        if (Grid == null) return;

        for (int i = 0; i < ticks; i++)
        {
            StepLiquidGravity();
            StepLiquidSpread();
            StepHeatDiffusion();
        }
    }

    /// <summary>
    /// Falling pass: for each column, iterated bottom-up, moves liquid into the cell below
    /// while it has capacity (maxLiquidPerCell). Mutates the current buffer directly (no
    /// double buffer needed) — bottom-up order means a row's fall is resolved against a row
    /// already settled this step, so liquid can cascade multiple rows in one tick without any
    /// cell being moved twice. Exactly conserves total liquid (pure transfer between cells).
    /// </summary>
    private void StepLiquidGravity()
    {
        for (int y = 1; y < Grid.Height; y++)
        {
            for (int x = 0; x < Grid.Width; x++)
            {
                float here = Grid.GetLiquid(x, y);
                if (here <= 0f) continue;

                float below = Grid.GetLiquid(x, y - 1);
                float room = maxLiquidPerCell - below;
                if (room <= 0f) continue;

                float moved = Mathf.Min(here, room);
                Grid.SetLiquid(x, y, here - moved);
                Grid.SetLiquid(x, y - 1, below + moved);
            }
        }
    }

    /// <summary>
    /// Horizontal settling pass: equalizes a fraction (spreadRate) of the liquid difference
    /// with left/right neighbors. Reads only the current buffer and writes the next buffer so
    /// no cell's result is biased by iteration order, then swaps. The symmetric difference
    /// formula makes every interior exchange sum to zero, so total liquid is exactly conserved.
    /// </summary>
    private void StepLiquidSpread()
    {
        for (int y = 0; y < Grid.Height; y++)
        {
            for (int x = 0; x < Grid.Width; x++)
            {
                float here = Grid.GetLiquid(x, y);
                float delta = 0f;

                if (x > 0) delta += (Grid.GetLiquid(x - 1, y) - here) * spreadRate * 0.5f;
                if (x < Grid.Width - 1) delta += (Grid.GetLiquid(x + 1, y) - here) * spreadRate * 0.5f;

                Grid.SetNextLiquid(x, y, Mathf.Max(0f, here + delta));
            }
        }

        Grid.SwapLiquidBuffers();
    }

    /// <summary>
    /// Moves each cell's temperature toward the average of its in-bounds 4-neighbors by
    /// diffusionRate, then relaxes slightly toward ambientTemperature. Reads only the current
    /// buffer and writes the next buffer, then swaps, so the pass is unbiased by iteration order.
    /// </summary>
    private void StepHeatDiffusion()
    {
        for (int y = 0; y < Grid.Height; y++)
        {
            for (int x = 0; x < Grid.Width; x++)
            {
                float here = Grid.GetTemp(x, y);

                float neighborSum = 0f;
                int neighborCount = 0;
                if (x > 0) { neighborSum += Grid.GetTemp(x - 1, y); neighborCount++; }
                if (x < Grid.Width - 1) { neighborSum += Grid.GetTemp(x + 1, y); neighborCount++; }
                if (y > 0) { neighborSum += Grid.GetTemp(x, y - 1); neighborCount++; }
                if (y < Grid.Height - 1) { neighborSum += Grid.GetTemp(x, y + 1); neighborCount++; }

                float average = neighborCount > 0 ? neighborSum / neighborCount : here;
                float next = Mathf.Lerp(here, average, diffusionRate);
                next = Mathf.Lerp(next, ambientTemperature, ambientLossRate);

                Grid.SetNextTemp(x, y, next);
            }
        }

        Grid.SwapTempBuffers();
    }

    /// <summary>Seeds a liquid + heat blob at the top-center of the grid so the sim visibly does something.</summary>
    private void SeedBlob()
    {
        int centerX = Grid.Width / 2;
        int topY = Grid.Height - 1;

        for (int y = topY - seedRadius; y <= topY; y++)
        {
            for (int x = centerX - seedRadius; x <= centerX + seedRadius; x++)
            {
                if (!Grid.InBounds(x, y)) continue;
                Grid.SetLiquid(x, y, maxLiquidPerCell);
                Grid.SetTemp(x, y, ambientTemperature + 40f);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        if (Grid == null) return;

        for (int y = 0; y < Grid.Height; y++)
        {
            for (int x = 0; x < Grid.Width; x++)
            {
                float liquidAmount = Grid.GetLiquid(x, y);
                float temp = Grid.GetTemp(x, y);
                Vector3 cellCenter = transform.position + new Vector3((x + 0.5f) * cellSize, (y + 0.5f) * cellSize, 0f);

                if (liquidAmount > 0.01f)
                {
                    float alpha = Mathf.Clamp01(liquidAmount / maxLiquidPerCell);
                    Gizmos.color = new Color(0.1f, 0.35f, 0.9f, alpha);
                    Gizmos.DrawCube(cellCenter, Vector3.one * (cellSize * 0.9f));
                }

                float heatT = Mathf.InverseLerp(ambientTemperature, ambientTemperature + 60f, temp);
                if (heatT > 0.02f)
                {
                    Gizmos.color = new Color(1f, 0.2f, 0.1f, Mathf.Clamp01(heatT) * 0.5f);
                    Gizmos.DrawWireCube(cellCenter, Vector3.one * cellSize);
                }
            }
        }
    }
}
