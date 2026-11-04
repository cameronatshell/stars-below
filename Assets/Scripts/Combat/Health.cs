using System;
using UnityEngine;

/// <summary>
/// Routes incoming <see cref="DamageInfo"/> through the owning <see cref="CharacterStats"/>'
/// Toughness for mitigation, then applies the result to its <see cref="Vital"/> health pool.
/// This is the standard <see cref="IDamageable"/> implementation for any character.
/// </summary>
[RequireComponent(typeof(CharacterStats))]
public class Health : MonoBehaviour, IDamageable
{
    [Header("Mitigation")]
    [Tooltip("Flat damage reduction per point of Toughness, applied before the minimum-damage floor.")]
    [SerializeField] private float defensePerToughness = 0.5f;

    [Tooltip("Minimum damage that always gets through, regardless of mitigation.")]
    [SerializeField] private int minDamage = 1;

    [Header("Death")]
    [Tooltip("If true, this GameObject is destroyed automatically after OnDied fires. Leave false to let a listener decide (ragdoll, respawn, loot drop, etc.).")]
    [SerializeField] private bool destroyOnDeath = false;

    [Tooltip("If true, publishes PlayerDiedEvent on the EventBus when health is depleted (e.g. for player death sting audio).")]
    [SerializeField] private bool broadcastPlayerDeath = false;

    private CharacterStats stats;
    private bool diedFired;

    /// <summary>Fires with the final (post-mitigation) damage after it has been applied.</summary>
    public event Action<DamageInfo> OnDamaged;

    /// <summary>Fires once, the moment health first reaches zero.</summary>
    public event Action OnDied;

    /// <summary>True once health has reached zero.</summary>
    public bool IsDead => stats.Health.Current <= 0;

    public Transform Transform => transform;

    void Awake()
    {
        stats = GetComponent<CharacterStats>();
    }

    void OnEnable()
    {
        // Subscribed in OnEnable (not Awake) since OnEnable is guaranteed to run only
        // after every component's Awake in the scene has completed, so stats.Health is
        // guaranteed to exist regardless of component order on this GameObject.
        stats.Health.OnDepleted += HandleDepleted;
    }

    void OnDisable()
    {
        stats.Health.OnDepleted -= HandleDepleted;
    }

    void OnDestroy()
    {
        stats.Health.OnDepleted -= HandleDepleted;
    }

    /// <summary>
    /// Applies mitigation from Toughness and forwards the result to the health Vital.
    /// No-op if already dead.
    /// </summary>
    public void ApplyDamage(DamageInfo info)
    {
        if (IsDead) return;

        int defense = Mathf.FloorToInt(stats.GetAttribute(AttributeType.Toughness) * defensePerToughness);
        int final = Mathf.Max(minDamage, info.amount - defense);

        stats.Health.TakeDamage(final);

        info.amount = final;
        OnDamaged?.Invoke(info);
    }

    private void HandleDepleted()
    {
        if (diedFired) return;
        diedFired = true;

        OnDied?.Invoke();

        if (broadcastPlayerDeath)
            EventBus.Publish(new PlayerDiedEvent());

        if (destroyOnDeath)
            Destroy(gameObject);
    }
}
