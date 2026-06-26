using UnityEngine;

/// <summary>
/// Spawns an enclosed 3D cube around the player with coloured, labelled walls
/// and a point light inside. Useful for verifying rotation visually.
/// Delete when you start real level design.
/// </summary>
public class DebugShaft : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private float halfSize = 15f;
    [SerializeField] private float wallThickness = 0.2f;
    [SerializeField] private float lightIntensity = 1.5f;
    [SerializeField] private float lightRange = 60f;

    private Material CreateMaterial(Color color)
    {
        // Try URP shaders first, fall back to Standard
        Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                     ?? Shader.Find("Universal Render Pipeline/Unlit")
                     ?? Shader.Find("Standard");

        var mat = new Material(shader);
        mat.SetColor("_BaseColor", color); // URP uses _BaseColor
        mat.color = color;                 // Standard fallback uses _Color
        return mat;
    }

    void Start()
    {
        Vector3 centre = player != null ? player.position : Vector3.zero;

        var root = new GameObject("DebugShaft");
        root.transform.position = centre;

        float s = halfSize;
        float full = halfSize * 2f;

        // Four directional walls
        CreateWall(root.transform, ShaftWallDirection.North, "NORTH",
            new Color(0.2f, 0.4f, 0.8f),
            new Vector3(0f, 0f, s + wallThickness / 2f),
            new Vector3(full, full, wallThickness));

        CreateWall(root.transform, ShaftWallDirection.South, "SOUTH",
            new Color(0.8f, 0.2f, 0.2f),
            new Vector3(0f, 0f, -s - wallThickness / 2f),
            new Vector3(full, full, wallThickness));

        CreateWall(root.transform, ShaftWallDirection.East, "EAST",
            new Color(0.2f, 0.7f, 0.3f),
            new Vector3(s + wallThickness / 2f, 0f, 0f),
            new Vector3(wallThickness, full, full));

        CreateWall(root.transform, ShaftWallDirection.West, "WEST",
            new Color(0.9f, 0.7f, 0.1f),
            new Vector3(-s - wallThickness / 2f, 0f, 0f),
            new Vector3(wallThickness, full, full));

        // Floor
        CreatePanel(root.transform, "Floor",
            new Color(0.3f, 0.3f, 0.3f),
            new Vector3(0f, -s - wallThickness / 2f, 0f),
            new Vector3(full, wallThickness, full));

        // Ceiling
        CreatePanel(root.transform, "Ceiling",
            new Color(0.15f, 0.15f, 0.15f),
            new Vector3(0f, s + wallThickness / 2f, 0f),
            new Vector3(full, wallThickness, full));

        // Point light at centre
        var lightGo = new GameObject("DebugLight");
        lightGo.transform.SetParent(root.transform);
        lightGo.transform.localPosition = Vector3.zero;
        var pointLight = lightGo.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.intensity = lightIntensity;
        pointLight.range = lightRange;
        pointLight.color = Color.white;
    }

    private void CreateWall(Transform parent, ShaftWallDirection dir, string label,
        Color color, Vector3 localPos, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = $"Wall_{label}";
        go.transform.SetParent(parent);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material = CreateMaterial(color);

        var wp = go.AddComponent<WallPiece>();
        wp.Direction = dir;

        // Label — orient text to face inward
        var textGo = new GameObject($"Label_{label}");
        textGo.transform.SetParent(parent);
        textGo.transform.localPosition = localPos;
        textGo.transform.localScale = Vector3.one * 0.5f;

        // Rotate so text faces toward the centre of the cube
        textGo.transform.localRotation = dir switch
        {
            ShaftWallDirection.North => Quaternion.identity,
            ShaftWallDirection.South => Quaternion.Euler(0f, 180f, 0f),
            ShaftWallDirection.East  => Quaternion.Euler(0f, 90f, 0f),
            ShaftWallDirection.West  => Quaternion.Euler(0f, -90f, 0f),
            _ => Quaternion.identity
        };

        // Pull the text slightly inward so it's not z-fighting with the wall
        textGo.transform.localPosition -= textGo.transform.forward * 0.15f;

        var tm = textGo.AddComponent<TextMesh>();
        tm.text = label;
        tm.fontSize = 100;
        tm.characterSize = 1f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = Color.white;
        tm.fontStyle = FontStyle.Bold;

        var labelWp = textGo.AddComponent<WallPiece>();
        labelWp.Direction = dir;
    }

    private void CreatePanel(Transform parent, string name, Color color,
        Vector3 localPos, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material = CreateMaterial(color);
    }
}
