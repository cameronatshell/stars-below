using System;
using UnityEngine;

/// <summary>
/// Authoritative game clock for the day/night cycle. Tracks normalized time-of-day,
/// day count, and exposes hour/day change events. Visual-agnostic — lighting and sky
/// are driven separately by <see cref="DayNightVisuals"/>.
/// </summary>
public class TimeService : MonoBehaviour
{
    public static TimeService Instance { get; private set; }

    [Header("Configuration")]
    [Tooltip("Real-world minutes for one full 24-hour in-game day.")]
    [SerializeField] private float dayLengthMinutes = 1f;

    [Tooltip("Normalized start time (0 = midnight, 0.25 = 6:00 AM, 0.5 = noon).")]
    [Range(0f, 1f)]
    [SerializeField] private float startTimeOfDay = 0.25f;

    [Tooltip("When enabled, time advances automatically each frame.")]
    [SerializeField] private bool autoAdvance = true;

    /// <summary>Normalized time of day in [0, 1).</summary>
    public float TimeOfDay01 { get; private set; }

    /// <summary>Number of full day cycles elapsed since start.</summary>
    public int DayCount { get; private set; }

    /// <summary>Current hour on a 24-hour clock (0–24, derived from TimeOfDay01).</summary>
    public float Hour24 => TimeOfDay01 * 24f;

    /// <summary>When true, automatic time advancement is suspended.</summary>
    public bool Paused { get; set; }

    /// <summary>Fires with the new integer hour (0–23) when the whole-hour value changes.</summary>
    public event Action<int> OnHourChanged;

    /// <summary>Fires with the new DayCount when the day wraps past 1.0.</summary>
    public event Action<int> OnDayChanged;

    private int lastHour;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        TimeOfDay01 = Wrap01(startTimeOfDay);
        lastHour = GetHourFromTime(TimeOfDay01);
    }

    void Update()
    {
        if (!autoAdvance || Paused || dayLengthMinutes <= 0f) return;

        float delta = WorldClock.Instance != null ? WorldClock.Instance.ScaledDeltaTime : Time.deltaTime;
        TimeOfDay01 += delta / (dayLengthMinutes * 60f);
        AdvanceDaysWhileWrapped();
        CheckHourChanged();
    }

    /// <summary>Sets normalized time-of-day, wrapping into [0, 1).</summary>
    public void SetTimeOfDay01(float t)
    {
        TimeOfDay01 = Wrap01(t);
        CheckHourChanged();
    }

    /// <summary>Sets time from a 24-hour clock value (0–24).</summary>
    public void SetHour(float hour24)
    {
        SetTimeOfDay01(hour24 / 24f);
    }

    /// <summary>Advances time by the given number of hours, wrapping days as needed.</summary>
    public void AddHours(float hours)
    {
        TimeOfDay01 += hours / 24f;
        AdvanceDaysWhileWrapped();
        CheckHourChanged();
    }

    void AdvanceDaysWhileWrapped()
    {
        while (TimeOfDay01 >= 1f)
        {
            TimeOfDay01 -= 1f;
            DayCount++;
            OnDayChanged?.Invoke(DayCount);
        }

        while (TimeOfDay01 < 0f)
        {
            TimeOfDay01 += 1f;
            DayCount--;
            OnDayChanged?.Invoke(DayCount);
        }
    }

    void CheckHourChanged()
    {
        int hour = GetHourFromTime(TimeOfDay01);
        if (hour == lastHour) return;

        lastHour = hour;
        OnHourChanged?.Invoke(hour);
    }

    static float Wrap01(float t)
    {
        t %= 1f;
        if (t < 0f) t += 1f;
        return t;
    }

    static int GetHourFromTime(float t)
    {
        return Mathf.FloorToInt(t * 24f) % 24;
    }
}
