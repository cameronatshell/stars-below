using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewShaft", menuName = "Devolve/Shaft Config")]
public class ShaftConfig : ScriptableObject
{
    [Tooltip("Unique shaft identifier (e.g. 'village_main', 'wastes_cave_01').")]
    public string shaftId;

    [Tooltip("Half-extent of the shaft cross-section in world units.")]
    public float shaftWidth = 15f;

    [Tooltip("World-space position of depth 0 (the shaft mouth / entrance).")]
    public Vector3 worldOrigin;

    [Tooltip("Ordered list of chunks from shallowest to deepest.")]
    public List<ChunkConfig> chunks = new List<ChunkConfig>();

    [Tooltip("Visual / gameplay theme identifier.")]
    public string biome;
}
