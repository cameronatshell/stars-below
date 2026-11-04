using System.Text;

/// <summary>
/// Deterministic syllable-based generator for person names, place names, and
/// epithet titles. Given the same <see cref="System.Random"/> sequence, produces
/// the same names every time — callers own and seed the RNG, this class never
/// creates its own randomness.
/// </summary>
public class NameGenerator
{
    private readonly System.Random rng;

    private static readonly string[] openSyllables =
    {
        "Kael", "Bren", "Thal", "Or", "Sil", "Ver", "Dor", "Ash",
        "Mor", "Val", "Fen", "Gris", "Ith", "Ked", "Lor", "Nyx",
    };

    private static readonly string[] closeSyllables =
    {
        "an", "eth", "or", "in", "us", "wyn", "ard", "iel",
        "ok", "ash", "ryn", "old", "en", "ith", "ur", "ave",
    };

    private static readonly string[] placePrefixes =
    {
        "Iron", "Deep", "High", "Sun", "Cold", "Hollow", "Grey", "Black",
        "Silver", "Amber", "Old", "Far", "Salt", "Wind", "Ember", "Stone",
    };

    private static readonly string[] placeSuffixes =
    {
        "hold", "reach", "fall", "spire", "gate", "mere", "haven", "watch",
        "vale", "wick", "grove", "crag", "ford", "keep", "moor", "shire",
    };

    private static readonly string[] epithetAdjectives =
    {
        "Sunderer", "Unbroken", "Wise", "Cruel", "Silent", "Wanderer",
        "Kindler", "Reclaimer", "Ashbringer", "Kingmaker", "Exile", "Warden",
    };

    /// <summary>Wraps an existing, already-seeded RNG. The RNG is never created here.</summary>
    public NameGenerator(System.Random rng)
    {
        this.rng = rng;
    }

    /// <summary>Generates a plausible person name from two-to-three syllables.</summary>
    public string PersonName()
    {
        var sb = new StringBuilder();
        sb.Append(openSyllables[rng.Next(openSyllables.Length)]);
        sb.Append(closeSyllables[rng.Next(closeSyllables.Length)]);

        if (rng.Next(3) == 0)
            sb.Append(closeSyllables[rng.Next(closeSyllables.Length)]);

        return sb.ToString();
    }

    /// <summary>Generates a plausible place name as a joined "&lt;Prefix&gt;&lt;suffix&gt;".</summary>
    public string PlaceName()
    {
        string prefix = placePrefixes[rng.Next(placePrefixes.Length)];
        string suffix = placeSuffixes[rng.Next(placeSuffixes.Length)];
        return prefix + suffix;
    }

    /// <summary>Generates an epithet title such as "the Sunderer".</summary>
    public string EpithetTitle()
    {
        return "the " + epithetAdjectives[rng.Next(epithetAdjectives.Length)];
    }
}
