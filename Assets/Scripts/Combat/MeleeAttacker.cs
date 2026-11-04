using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Performs a single melee swing on demand via <see cref="TryAttack"/>: an overlap-sphere
/// hit-test in front of the attacker that damages every valid <see cref="IDamageable"/>
/// found, once each. Deliberately has no notion of time or ticks — whatever drives combat
/// (player input, an AI brain, a future tick system) calls <see cref="TryAttack"/> and this
/// component only enforces its own real-time cooldown between swings.
/// </summary>
public class MeleeAttacker : MonoBehaviour
{
    [Header("Swing Shape")]
    [Tooltip("Distance in front of the attacker the swing reaches. The overlap sphere is centered halfway along this distance unless AttackOrigin is assigned.")]
    [SerializeField] private float range = 1.5f;

    [Tooltip("Radius of the overlap sphere used to detect targets.")]
    [SerializeField] private float radius = 0.75f;

    [Tooltip("Optional explicit origin for the swing (e.g. a weapon tip). If unassigned, an origin in front of this transform is used instead.")]
    [SerializeField] private Transform attackOrigin;

    [Header("Damage")]
    [Tooltip("Base damage dealt before Strength scaling.")]
    [SerializeField] private int baseDamage = 5;

    [Tooltip("Additional damage per point of Strength.")]
    [SerializeField] private float damagePerStrength = 0.5f;

    [Tooltip("Damage type applied to every hit from this attacker.")]
    [SerializeField] private DamageType damageType = DamageType.Physical;

    [Header("Targeting")]
    [Tooltip("Layers the overlap check considers when looking for targets.")]
    [SerializeField] private LayerMask targetMask = ~0;

    [Header("Cooldown")]
    [Tooltip("Minimum real-world seconds between swings. A tick-based combat layer can override this gate later; this is just the POC default.")]
    [SerializeField] private float attackCooldown = 0.5f;

    private CharacterStats stats;
    private Health ownHealth;
    private float cooldownRemaining;
    private readonly HashSet<IDamageable> hitThisSwing = new HashSet<IDamageable>();

    /// <summary>Fires once per executed swing, whether or not it connected with anything.</summary>
    public event Action OnAttackPerformed;

    void Awake()
    {
        stats = GetComponent<CharacterStats>();
        ownHealth = GetComponentInParent<Health>();
    }

    void Update()
    {
        if (cooldownRemaining > 0f)
            cooldownRemaining -= Time.deltaTime;
    }

    /// <summary>
    /// Executes a melee swing if not on cooldown: damages every distinct valid target
    /// found in the overlap sphere, once each, skipping self and already-dead targets.
    /// Returns false if the swing was blocked by cooldown; true if it executed (even if
    /// it hit nothing).
    /// </summary>
    public bool TryAttack()
    {
        if (cooldownRemaining > 0f) return false;

        Vector3 origin = attackOrigin != null
            ? attackOrigin.position
            : transform.position + transform.forward * (range * 0.5f);

        int strength = stats != null ? stats.GetAttribute(AttributeType.Strength) : 0;
        int amount = baseDamage + Mathf.FloorToInt(strength * damagePerStrength);

        hitThisSwing.Clear();

        Collider[] overlaps = Physics.OverlapSphere(origin, radius, targetMask);
        for (int i = 0; i < overlaps.Length; i++)
        {
            IDamageable target = overlaps[i].GetComponentInParent<IDamageable>();
            if (target == null) continue;
            if (IsSelf(target)) continue;
            if (target.IsDead) continue;
            if (!hitThisSwing.Add(target)) continue;

            target.ApplyDamage(new DamageInfo(amount, damageType, gameObject));
        }

        cooldownRemaining = attackCooldown;
        OnAttackPerformed?.Invoke();
        return true;
    }

    private bool IsSelf(IDamageable target)
    {
        if (target == ownHealth) return true;
        return target is Component component && component.transform.IsChildOf(transform.root);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 origin = attackOrigin != null
            ? attackOrigin.position
            : transform.position + transform.forward * (range * 0.5f);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(origin, radius);
    }
}
