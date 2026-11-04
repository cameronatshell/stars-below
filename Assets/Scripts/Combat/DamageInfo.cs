using UnityEngine;

/// <summary>
/// A single instance of damage traveling from a source to an <see cref="IDamageable"/>.
/// Plain data payload passed by value; nothing here applies mitigation — that is the
/// receiving <see cref="IDamageable"/>'s responsibility.
/// </summary>
[System.Serializable]
public struct DamageInfo
{
    public int amount;
    public DamageType type;
    public GameObject source;

    public DamageInfo(int amount, DamageType type, GameObject source)
    {
        this.amount = amount;
        this.type = type;
        this.source = source;
    }
}
