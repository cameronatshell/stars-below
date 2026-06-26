using UnityEngine;

/// <summary>
/// Placeholder procedural chunk generator. Uses the chunk's seed and depth
/// to deterministically produce shaft geometry: platforms on the Ground layer,
/// four walls with WallPiece components, GrapplePoints above some platforms,
/// and a point light for visibility. Replace the generation logic with real
/// PCG algorithms when ready -- the contract is just: return a GameObject
/// tree that follows chunk prefab conventions.
/// </summary>
public class ProceduralChunkGenerator : IChunkGenerator
{
    private static readonly Color[] wallColors =
    {
        new Color(0.2f, 0.4f, 0.8f), // North
        new Color(0.2f, 0.7f, 0.3f), // East
        new Color(0.8f, 0.2f, 0.2f), // South
        new Color(0.9f, 0.7f, 0.1f), // West
    };

    public GameObject Generate(ChunkConfig config, ShaftConfig shaft)
    {
        var rng = new System.Random(HashSeed(config.seed, config.depthStart));

        var root = new GameObject($"PCG_{config.chunkId}");
        int chunkHeight = config.depthEnd - config.depthStart;
        float width = shaft.shaftWidth;
        int groundLayer = LayerMask.NameToLayer("Ground");

        GenerateWalls(root.transform, chunkHeight, width);
        GeneratePlatforms(root.transform, rng, chunkHeight, width, groundLayer);
        GenerateLight(root.transform, chunkHeight);

        return root;
    }

    private void GenerateWalls(Transform root, int chunkHeight, float width)
    {
        float wallThickness = 0.2f;

        var wallDefs = new[]
        {
            (dir: ShaftWallDirection.North, pos: new Vector3(0f, 0f, width + wallThickness / 2f),
                scale: new Vector3(width * 2f, chunkHeight, wallThickness)),

            (dir: ShaftWallDirection.East, pos: new Vector3(width + wallThickness / 2f, 0f, 0f),
                scale: new Vector3(wallThickness, chunkHeight, width * 2f)),

            (dir: ShaftWallDirection.South, pos: new Vector3(0f, 0f, -width - wallThickness / 2f),
                scale: new Vector3(width * 2f, chunkHeight, wallThickness)),

            (dir: ShaftWallDirection.West, pos: new Vector3(-width - wallThickness / 2f, 0f, 0f),
                scale: new Vector3(wallThickness, chunkHeight, width * 2f)),
        };

        for (int i = 0; i < wallDefs.Length; i++)
        {
            var def = wallDefs[i];
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = $"Wall_{def.dir}";
            wall.transform.SetParent(root, false);
            wall.transform.localPosition = def.pos + Vector3.down * (chunkHeight * 0.5f);
            wall.transform.localScale = def.scale;

            var renderer = wall.GetComponent<Renderer>();
            renderer.material = CreateMaterial(wallColors[i]);

            var wp = wall.AddComponent<WallPiece>();
            wp.Direction = def.dir;
        }
    }

    private void GeneratePlatforms(Transform root, System.Random rng,
        int chunkHeight, float width, int groundLayer)
    {
        int platformCount = 3 + rng.Next(5);

        for (int i = 0; i < platformCount; i++)
        {
            float localY = -(float)(rng.NextDouble() * chunkHeight);
            float localX = (float)(rng.NextDouble() * 2.0 - 1.0) * width * 0.6f;
            float localZ = (float)(rng.NextDouble() * 2.0 - 1.0) * width * 0.6f;
            float platWidth = 2f + (float)(rng.NextDouble() * 6.0);
            float platDepth = 2f + (float)(rng.NextDouble() * 6.0);

            var platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            platform.name = $"Platform_{i}";
            platform.transform.SetParent(root, false);
            platform.transform.localPosition = new Vector3(localX, localY, localZ);
            platform.transform.localScale = new Vector3(platWidth, 0.5f, platDepth);

            if (groundLayer >= 0)
                platform.layer = groundLayer;

            var renderer = platform.GetComponent<Renderer>();
            renderer.material = CreateMaterial(new Color(0.35f, 0.35f, 0.35f));

            if (rng.NextDouble() < 0.4)
            {
                var gpGo = new GameObject($"GrapplePoint_{i}");
                gpGo.transform.SetParent(root, false);
                gpGo.transform.localPosition = new Vector3(localX, localY + 1.5f, localZ);
                gpGo.AddComponent<GrapplePoint>();
            }
        }
    }

    private void GenerateLight(Transform root, int chunkHeight)
    {
        var lightGo = new GameObject("ChunkLight");
        lightGo.transform.SetParent(root, false);
        lightGo.transform.localPosition = Vector3.down * (chunkHeight * 0.5f);
        var pointLight = lightGo.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.intensity = 1.5f;
        pointLight.range = chunkHeight + 20f;
        pointLight.color = Color.white;
    }

    private static Material CreateMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                     ?? Shader.Find("Universal Render Pipeline/Unlit")
                     ?? Shader.Find("Standard");

        var mat = new Material(shader);
        mat.SetColor("_BaseColor", color);
        mat.color = color;
        return mat;
    }

    private static int HashSeed(int seed, int depth)
    {
        unchecked
        {
            int h = seed * 397;
            h ^= depth;
            h *= 16777619;
            return h;
        }
    }
}
