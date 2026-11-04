using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Discrete tick economy layered over <see cref="WorldClock"/>'s scaled world-time.
/// Accumulates <see cref="WorldClock.ScaledDeltaTime"/> and fires a tick every
/// <c>secondsPerTick</c> of scaled time elapsed, driving AI/status/sim actors that
/// implement <see cref="ITickable"/> instead of running every frame.
/// </summary>
public class TickDirector : MonoBehaviour
{
    public static TickDirector Instance { get; private set; }

    [Header("Configuration")]
    [Tooltip("World-seconds of scaled time per discrete tick.")]
    [SerializeField] private float secondsPerTick = 0.15f;

    /// <summary>Total number of ticks elapsed since this director started running.</summary>
    public long TotalTicks { get; private set; }

    /// <summary>Fires after one or more ticks elapse this frame, with the tick count.</summary>
    public event Action<int> OnTick;

    private readonly List<ITickable> tickables = new List<ITickable>();
    private float accumulator;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        if (WorldClock.Instance == null || secondsPerTick <= 0f) return;

        accumulator += WorldClock.Instance.ScaledDeltaTime;

        int ticksElapsed = 0;
        while (accumulator >= secondsPerTick)
        {
            accumulator -= secondsPerTick;
            ticksElapsed++;
        }

        if (ticksElapsed <= 0) return;

        TotalTicks += ticksElapsed;
        NotifyTickables(ticksElapsed);
        OnTick?.Invoke(ticksElapsed);
    }

    /// <summary>Registers a tickable to receive OnTick calls. Safe to call from OnEnable.</summary>
    public void Register(ITickable tickable)
    {
        if (tickable == null || tickables.Contains(tickable)) return;
        tickables.Add(tickable);
    }

    /// <summary>Unregisters a previously registered tickable. Safe to call from OnDisable.</summary>
    public void Unregister(ITickable tickable)
    {
        if (tickable == null) return;
        tickables.Remove(tickable);
    }

    private void NotifyTickables(int ticksElapsed)
    {
        // Iterate a snapshot so a tickable registering/unregistering in response to
        // OnTick (e.g. dying, spawning) can't corrupt this loop.
        var snapshot = tickables.ToArray();
        for (int i = 0; i < snapshot.Length; i++)
        {
            snapshot[i]?.OnTick(ticksElapsed);
        }
    }
}
