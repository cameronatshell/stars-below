using UnityEngine;

/// <summary>
/// Script-driven, kinematic melee enemy AI. Combines two time layers: continuous
/// movement and facing in <see cref="Update"/>, driven by
/// <see cref="WorldClock.ScaledDeltaTime"/> so it visibly slows/freezes with the
/// world alongside the player; and a discrete Agility-driven energy economy in
/// <see cref="OnTick"/> that gates how often it actually swings via
/// <see cref="MeleeAttacker.TryAttack"/>. Perceives the player by tag and drives a
/// simple Idle/Chase/Attack state machine off planar distance. Stops acting once
/// its own <see cref="Health"/> dies.
/// </summary>
[RequireComponent(typeof(CharacterStats))]
[RequireComponent(typeof(Health))]
[RequireComponent(typeof(MeleeAttacker))]
public class TickEnemy : MonoBehaviour, ITickable
{
    /// <summary>Perception/behavior state driving both the Update motion layer and the OnTick attack gate.</summary>
    public enum EnemyState
    {
        Idle,
        Chase,
        Attack
    }

    // Small multiple of attackEnergyCost energy is allowed to bank while out of Attack
    // range, so the enemy can swing immediately on arrival instead of waiting a full
    // tick's worth of Agility once it's finally in range.
    private const float MaxBankedEnergyMultiplier = 3f;

    [Header("Perception")]
    [Tooltip("Planar distance at or below which the enemy notices and chases the player. Beyond this, it stays Idle.")]
    [SerializeField] private float aggroRange = 12f;

    [Tooltip("Planar distance at or below which the enemy stops closing and attacks instead of chasing.")]
    [SerializeField] private float attackRange = 1.8f;

    [Header("Motion")]
    [Tooltip("World-scaled units per second moved toward the player while chasing.")]
    [SerializeField] private float moveSpeed = 3.5f;

    [Tooltip("Slerp rate (scaled by ScaledDeltaTime) used to turn to face the player while chasing or attacking.")]
    [SerializeField] private float turnSpeed = 10f;

    [Header("Attack Economy")]
    [Tooltip("Energy cost of a single attack attempt. Energy accrues each tick at a rate of Agility per tick, so higher-Agility enemies attack more often.")]
    [SerializeField] private float attackEnergyCost = 10f;

    private CharacterStats stats;
    private Health health;
    private MeleeAttacker meleeAttacker;

    private Transform playerTransform;
    private IDamageable playerDamageable;

    private EnemyState state = EnemyState.Idle;
    private float energy;

    void Awake()
    {
        stats = GetComponent<CharacterStats>();
        health = GetComponent<Health>();
        meleeAttacker = GetComponent<MeleeAttacker>();

        health.OnDied += HandleDied;
    }

    void OnEnable()
    {
        TickDirector.Instance?.Register(this);
    }

    void OnDisable()
    {
        TickDirector.Instance?.Unregister(this);
    }

    void OnDestroy()
    {
        health.OnDied -= HandleDied;
    }

    void Update()
    {
        if (health.IsDead) return;

        FindPlayerIfNeeded();
        if (playerTransform == null) return;

        UpdateState();

        if (WorldClock.Instance == null) return;

        float scaledDeltaTime = WorldClock.Instance.ScaledDeltaTime;

        if (state == EnemyState.Chase)
            MoveTowardPlayer(scaledDeltaTime);

        if (state == EnemyState.Chase || state == EnemyState.Attack)
            FacePlayer(scaledDeltaTime);
    }

    /// <summary>
    /// Discrete action economy: accrues energy from Agility, then spends it on attack
    /// attempts (still gated by MeleeAttacker's own real-time cooldown) whenever in
    /// Attack range. Energy keeps accruing (capped to a small bank) even while out of
    /// range, so the enemy isn't left waiting once it arrives.
    /// </summary>
    public void OnTick(int ticks)
    {
        if (health.IsDead) return;

        energy += stats.GetAttribute(AttributeType.Agility) * ticks;
        energy = Mathf.Min(energy, attackEnergyCost * MaxBankedEnergyMultiplier);

        while (energy >= attackEnergyCost)
        {
            if (state == EnemyState.Attack && meleeAttacker.TryAttack())
                energy -= attackEnergyCost;
            else
                break;
        }
    }

    private void FindPlayerIfNeeded()
    {
        if (playerTransform != null) return;

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null) return;

        playerTransform = playerObject.transform;
        playerDamageable = playerObject.GetComponentInParent<Health>();
    }

    private void UpdateState()
    {
        if (playerDamageable != null && playerDamageable.IsDead)
        {
            state = EnemyState.Idle;
            return;
        }

        float distance = PlanarDistanceToPlayer();
        if (distance <= attackRange)
            state = EnemyState.Attack;
        else if (distance <= aggroRange)
            state = EnemyState.Chase;
        else
            state = EnemyState.Idle;
    }

    private float PlanarDistanceToPlayer()
    {
        Vector3 toPlayer = playerTransform.position - transform.position;
        toPlayer.y = 0f;
        return toPlayer.magnitude;
    }

    private void MoveTowardPlayer(float scaledDeltaTime)
    {
        Vector3 toPlayer = playerTransform.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.0001f) return;

        Vector3 newPosition = transform.position + toPlayer.normalized * (moveSpeed * scaledDeltaTime);
        newPosition.y = transform.position.y;
        transform.position = newPosition;
    }

    private void FacePlayer(float scaledDeltaTime)
    {
        Vector3 toPlayer = playerTransform.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.0001f) return;

        Quaternion targetRotation = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, scaledDeltaTime * turnSpeed);
    }

    private void HandleDied()
    {
        state = EnemyState.Idle;
        enabled = false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, aggroRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
