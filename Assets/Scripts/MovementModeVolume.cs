using UnityEngine;

/// <summary>
/// Trigger volume that flips the player into <see cref="MovementMode.Free"/> two-axis
/// planar movement while inside an authored area, and back to <see cref="MovementMode.Lateral"/>
/// on exit.
/// </summary>
[RequireComponent(typeof(Collider))]
public class MovementModeVolume : MonoBehaviour
{
    private Player player;

    void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        player = other.GetComponentInParent<Player>();
        if (player == null) return;

        player.SetMovementMode(MovementMode.Free);
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        if (player == null)
            player = other.GetComponentInParent<Player>();
        if (player == null) return;

        player.SetMovementMode(MovementMode.Lateral);
    }
}
