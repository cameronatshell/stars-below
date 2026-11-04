using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// Broad narrative flavor for an era or event, used to select tone-appropriate
/// templates when generating headlines, details, and derived flavor text.
/// </summary>
public enum EraTone
{
    Founding,
    Golden,
    War,
    Collapse,
    Rediscovery
}

/// <summary>
/// A named historical figure (ruler, warlord, inventor, etc.) referenced by one or
/// more <see cref="HistoricalEvent"/>s. Purely data; no behavior.
/// </summary>
[System.Serializable]
public class HistoricalFigure
{
    [Tooltip("Given name, possibly including an epithet (e.g. 'Brenor the Sunderer').")]
    public string name;

    [Tooltip("Role or rank this figure held (e.g. 'Warlord', 'Archon').")]
    public string title;

    [Tooltip("Year this figure was born.")]
    public int birthYear;

    [Tooltip("Year this figure died.")]
    public int deathYear;

    public override string ToString() => $"{title} {name} ({birthYear}\u2013{deathYear})";
}

/// <summary>
/// A single dated occurrence within an era: a short headline plus a longer detail
/// sentence. May reference a <see cref="HistoricalFigure"/> or place by name in its text.
/// </summary>
[System.Serializable]
public class HistoricalEvent
{
    [Tooltip("In-world year this event occurred.")]
    public int year;

    [Tooltip("Narrative tone of this event; normally matches its containing era.")]
    public EraTone tone;

    [Tooltip("Short player-facing summary of the event, suitable for a timeline entry.")]
    public string headline;

    [Tooltip("Longer player-facing sentence expanding on the headline.")]
    public string detail;
}

/// <summary>
/// A contiguous span of years sharing a dominant tone, containing the events that
/// occurred within it.
/// </summary>
[System.Serializable]
public class HistoricalEra
{
    [Tooltip("Player-facing name of this era (e.g. 'The Founding of Ironhold').")]
    public string name;

    [Tooltip("First year of this era, inclusive.")]
    public int startYear;

    [Tooltip("Last year of this era, inclusive.")]
    public int endYear;

    [Tooltip("Dominant narrative tone of this era.")]
    public EraTone tone;

    [Tooltip("Events that occurred during this era, in chronological order.")]
    public List<HistoricalEvent> events = new List<HistoricalEvent>();
}

/// <summary>
/// The full output of <see cref="HistoryGenerator.Generate"/>: a deterministic,
/// monotonic timeline of eras/events plus the named figures introduced along the way.
/// </summary>
[System.Serializable]
public class GeneratedHistory
{
    [Tooltip("Seed used to generate this history. Regenerating with this seed reproduces it exactly.")]
    public int seed;

    [Tooltip("Eras of the timeline, in chronological order.")]
    public List<HistoricalEra> eras = new List<HistoricalEra>();

    [Tooltip("All named figures introduced across the timeline, in order of introduction.")]
    public List<HistoricalFigure> figures = new List<HistoricalFigure>();

    /// <summary>Builds a human-readable, chronological rendering of the full timeline.</summary>
    public string ToTimelineString()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"=== History (seed {seed}) ===");

        for (int i = 0; i < eras.Count; i++)
        {
            HistoricalEra era = eras[i];
            sb.AppendLine($"-- {era.name} ({era.startYear}-{era.endYear}), a time of {era.tone} --");

            for (int j = 0; j < era.events.Count; j++)
            {
                HistoricalEvent evt = era.events[j];
                sb.AppendLine($"  [{evt.year}] {evt.headline}");
            }
        }

        return sb.ToString();
    }
}
