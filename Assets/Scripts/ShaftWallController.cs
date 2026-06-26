using UnityEngine;

/// <summary>
/// Hides the shaft wall closest to the camera so the player can see inside.
/// Works dynamically with any number of WallPiece components — nothing to wire
/// up by hand. Just place this on a manager GameObject in the scene.
///
/// Wall mapping (FacingIndex → hidden wall):
///   0 (camera looks +Z / North) → hide South wall
///   1 (camera looks +X / East)  → hide West  wall
///   2 (camera looks -Z / South) → hide North wall
///   3 (camera looks -X / West)  → hide East  wall
/// </summary>
public class ShaftWallController : MonoBehaviour
{
    private int lastHiddenWall = -1;

    void LateUpdate()
    {
        var rm = WorldRotationManager.Instance;
        if (rm == null) return;

        int hiddenWallIndex = (rm.FacingIndex + 2) % 4;
        if (hiddenWallIndex == lastHiddenWall) return;

        lastHiddenWall = hiddenWallIndex;
        var hiddenDir = (ShaftWallDirection)hiddenWallIndex;

        var pieces = WallPiece.All;
        for (int i = 0; i < pieces.Count; i++)
        {
            pieces[i].SetVisible(pieces[i].Direction != hiddenDir);
        }
    }
}
