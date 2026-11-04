using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Placeholder ASCII/tile renderer POC — a nod to Caves of Qud's tile/ASCII look. Toggled
/// with F1; while visible, draws a small deterministic character grid via <see cref="OnGUI"/>
/// using a monospace-ish label style. The grid is populated by a self-contained demo terrain
/// generator seeded from <see cref="seed"/>.
///
/// <para>This is placeholder-only: the demo generator fabricates its own terrain from noise.
/// A real implementation could instead sample actual world/sim data per cell (e.g. from
/// <see cref="SimGrid"/>/<see cref="CellSimulation"/>) and map each cell's state to a
/// character/color.</para>
/// </summary>
public class AsciiRenderer : MonoBehaviour
{
    [Header("Grid")]
    [Tooltip("Number of character columns in the grid.")]
    [SerializeField] private int cols = 48;

    [Tooltip("Number of character rows in the grid.")]
    [SerializeField] private int rows = 24;

    [Tooltip("Seed for the deterministic demo terrain generator.")]
    [SerializeField] private int seed = 12345;

    [Header("Rendering")]
    [Tooltip("Pixel size of each character cell.")]
    [SerializeField] private float cellPixelSize = 14f;

    [Tooltip("Screen-space top-left corner of the ASCII grid.")]
    [SerializeField] private Vector2 origin = new Vector2(20f, 20f);

    /// <summary>Whether the ASCII view is currently visible.</summary>
    public bool IsVisible { get; private set; }

    private char[,] grid;
    private GUIStyle cellStyle;
    private int builtCols = -1;
    private int builtRows = -1;
    private int builtSeed;

    void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.f1Key.wasPressedThisFrame)
            IsVisible = !IsVisible;
    }

    void OnGUI()
    {
        if (!IsVisible) return;

        EnsureStyles();
        EnsureGrid();

        GUI.Box(new Rect(origin.x - 4f, origin.y - 4f, cols * cellPixelSize + 8f, rows * cellPixelSize + 8f), "ASCII (F1)");

        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                var cellRect = new Rect(origin.x + x * cellPixelSize, origin.y + y * cellPixelSize, cellPixelSize, cellPixelSize);
                GUI.Label(cellRect, grid[x, y].ToString(), cellStyle);
            }
        }
    }

    void EnsureStyles()
    {
        if (cellStyle != null) return;

        cellStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Max(6, Mathf.RoundToInt(cellPixelSize * 0.8f)),
            normal = { textColor = Color.green },
        };
    }

    void EnsureGrid()
    {
        if (grid != null && builtCols == cols && builtRows == rows && builtSeed == seed) return;

        grid = GenerateDemoTerrain(cols, rows, seed);
        builtCols = cols;
        builtRows = rows;
        builtSeed = seed;
    }

    /// <summary>
    /// Fabricates a deterministic demo terrain purely from <paramref name="rngSeed"/>: mostly
    /// floor ('.') with scattered rock ('#'), rare liquid pools ('~'), and sparse air gaps
    /// (' '), plus the player ('@') marked at the grid center. Uses its own
    /// <see cref="System.Random"/> instance so it never disturbs Unity's global RNG stream.
    /// </summary>
    static char[,] GenerateDemoTerrain(int gridCols, int gridRows, int rngSeed)
    {
        var demoGrid = new char[gridCols, gridRows];
        var random = new System.Random(rngSeed);

        for (int y = 0; y < gridRows; y++)
        {
            for (int x = 0; x < gridCols; x++)
            {
                double roll = random.NextDouble();
                char terrain;
                if (roll < 0.12) terrain = '#';
                else if (roll < 0.16) terrain = '~';
                else if (roll < 0.20) terrain = ' ';
                else terrain = '.';

                demoGrid[x, y] = terrain;
            }
        }

        if (gridCols > 0 && gridRows > 0)
            demoGrid[gridCols / 2, gridRows / 2] = '@';

        return demoGrid;
    }
}
