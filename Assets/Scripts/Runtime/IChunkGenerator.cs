using UnityEngine;

/// <summary>
/// Interface for procedural chunk generation. Implementations produce
/// a GameObject hierarchy that follows chunk prefab conventions:
///
///   - Platforms/ground on the Ground layer (for Player.ProjectDepth BoxCasts)
///   - WallPiece components with Direction set (for ShaftWallController)
///   - GrapplePoint components on grapple targets
///   - Colliders on all solid surfaces
///
/// The returned root GameObject's local origin is the chunk's top edge.
/// ChunkInstantiator handles world-space positioning.
/// </summary>
public interface IChunkGenerator
{
    GameObject Generate(ChunkConfig config, ShaftConfig shaft);
}
