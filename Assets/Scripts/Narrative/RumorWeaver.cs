using System.Collections.Generic;
using System.Text;

/// <summary>
/// Weaves a <see cref="GeneratedHistory"/> into player-facing flavor text: a short
/// book-excerpt paragraph and a handful of NPC-style rumor lines. Only rephrases
/// events/figures that already exist in the given history — it never invents new facts.
/// </summary>
public static class RumorWeaver
{
    private static readonly string[] excerptOpeners =
    {
        "From a crumbling library, this page survives:",
        "Scrawled in the margin of an older text:",
        "A traveling scholar's journal records:",
        "Torn from the first chapter of a forgotten primer:",
    };

    private static readonly string[] rumorOpeners =
    {
        "They say", "Word is", "My grandmother used to say", "Folks around here whisper",
        "If the old records are true,", "Ask anyone in the market and they'll tell you",
    };

    /// <summary>Builds a short in-world book-excerpt paragraph drawn from a random era's events.</summary>
    public static string BookExcerpt(GeneratedHistory h, System.Random rng)
    {
        if (h.eras.Count == 0)
            return string.Empty;

        HistoricalEra era = h.eras[rng.Next(h.eras.Count)];
        string opener = excerptOpeners[rng.Next(excerptOpeners.Length)];

        var sb = new StringBuilder();
        sb.Append(opener);
        sb.Append(" \"");
        sb.Append($"{era.name} spanned the years {era.startYear} to {era.endYear}. ");

        if (era.events.Count > 0)
        {
            sb.Append(era.events[0].detail);
            sb.Append(' ');
        }

        if (era.events.Count > 1)
        {
            sb.Append(era.events[era.events.Count - 1].detail);
            sb.Append(' ');
        }

        sb.Append("Little else of that time remains to us.\"");
        return sb.ToString();
    }

    /// <summary>Builds up to <paramref name="count"/> short NPC-style rumor lines from distinct events.</summary>
    public static List<string> Rumors(GeneratedHistory h, int count, System.Random rng)
    {
        var rumors = new List<string>();

        var pool = new List<HistoricalEvent>();
        for (int i = 0; i < h.eras.Count; i++)
        {
            HistoricalEra era = h.eras[i];
            for (int j = 0; j < era.events.Count; j++)
                pool.Add(era.events[j]);
        }

        int rumorCount = count < pool.Count ? count : pool.Count;
        for (int i = 0; i < rumorCount; i++)
        {
            int index = rng.Next(pool.Count);
            HistoricalEvent evt = pool[index];
            pool.RemoveAt(index);

            string opener = rumorOpeners[rng.Next(rumorOpeners.Length)];
            rumors.Add($"{opener} that, in the year {evt.year}, {LowerFirst(evt.headline)}");
        }

        return rumors;
    }

    private static string LowerFirst(string s)
    {
        if (string.IsNullOrEmpty(s))
            return s;

        return char.ToLowerInvariant(s[0]) + s.Substring(1);
    }
}
