using UnityEngine;

/// <summary>
/// Splits a large ground cube into smaller tiles at runtime to work around
/// URP's incorrect culling of oversized meshes under an orbiting camera.
/// Attach to the ground Cube. Set maxTileSize to control the max size of
/// each piece (must be smaller than whatever scale triggers the culling bug).
/// </summary>
[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(MeshFilter))]
public class TileGround : MonoBehaviour
{
    [SerializeField] private float maxTileSize = 40f;

    void Awake()
    {
        Vector3 scale = transform.localScale;
        if (scale.x <= maxTileSize && scale.z <= maxTileSize) return;

        int tilesX = Mathf.CeilToInt(scale.x / maxTileSize);
        int tilesZ = Mathf.CeilToInt(scale.z / maxTileSize);
        float tileScaleX = scale.x / tilesX;
        float tileScaleZ = scale.z / tilesZ;

        var mat = GetComponent<MeshRenderer>().sharedMaterial;
        var mesh = GetComponent<MeshFilter>().sharedMesh;
        int layer = gameObject.layer;
        var tag = gameObject.tag;

        for (int x = 0; x < tilesX; x++)
        {
            for (int z = 0; z < tilesZ; z++)
            {
                float localX = (-scale.x * 0.5f + tileScaleX * 0.5f + x * tileScaleX) / scale.x;
                float localZ = (-scale.z * 0.5f + tileScaleZ * 0.5f + z * tileScaleZ) / scale.z;

                var tile = new GameObject($"GroundTile_{x}_{z}");
                tile.layer = layer;
                tile.tag = tag;
                tile.transform.SetParent(transform.parent, false);
                tile.transform.localPosition = transform.localPosition + transform.localRotation * new Vector3(localX * scale.x, 0f, localZ * scale.z);
                tile.transform.localRotation = transform.localRotation;
                tile.transform.localScale = new Vector3(tileScaleX, scale.y, tileScaleZ);

                tile.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = tile.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                var col = tile.AddComponent<BoxCollider>();
                col.size = Vector3.one;
            }
        }

        gameObject.SetActive(false);
    }
}
