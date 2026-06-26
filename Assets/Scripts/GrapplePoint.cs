using UnityEngine;

/// <summary>
/// Place this component on objects in the scene that the player can grapple to.
/// The GrappleRope system finds these by component search within range.
/// </summary>
public class GrapplePoint : MonoBehaviour
{
    void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, 0.3f);
        Gizmos.DrawIcon(transform.position, "d_AvatarPivot", true);
    }
}
