/// <summary>
/// Deterministically builds a <see cref="GeneratedHistory"/> — a monotonic timeline
/// of contiguous eras, each populated with tone-appropriate events referencing
/// generated figures and places. Threads a single <see cref="System.Random"/>
/// through generation so identical seeds always produce identical histories.
/// </summary>
public static class HistoryGenerator
{
    private const int StartYear = 1;
    private const int MinEraLength = 35;
    private const int MaxEraLength = 110;
    private const int MinEventsPerEra = 2;
    private const int MaxEventsPerEra = 4;

    private static readonly EraTone[] toneOrder =
    {
        EraTone.Founding, EraTone.Golden, EraTone.War, EraTone.Collapse, EraTone.Rediscovery,
    };

    private static readonly string[] foundingHeadlines =
    {
        "{0} founds {1}.",
        "The first stones of {1} are laid.",
        "{0} leads settlers to {1}.",
        "A charter is signed, and {1} is born.",
    };

    private static readonly string[] foundingDetails =
    {
        "Weary refugees follow {0} into the wilderness and raise the first walls of {1}.",
        "{0} drives a banner into the soil and declares {1} home for all who will work it.",
        "Surveyors mark out streets that will one day become the heart of {1}.",
        "{0} strikes a pact with the land itself, and {1} takes root where nothing grew before.",
    };

    private static readonly string[] goldenHeadlines =
    {
        "{1} flourishes under {0}.",
        "The Academy of {1} opens its doors.",
        "{0} completes the Great Aqueduct.",
        "Trade caravans crowd the roads to {1}.",
    };

    private static readonly string[] goldenDetails =
    {
        "Under {0}'s hand, {1} grows fat on trade, and its libraries swell with new learning.",
        "Scholars flock to {1}, drawn by {0}'s promise of patronage and peace.",
        "{0} orders the aqueducts finished, and clean water finally reaches every quarter of {1}.",
        "Merchants speak of {1} as the jewel of the age, and {0} as the hand that polished it.",
    };

    private static readonly string[] warHeadlines =
    {
        "{0} declares war on {1}.",
        "The Siege of {1} begins.",
        "{0} falls at the gates of {1}.",
        "Blood is spilled over the fields of {1}.",
    };

    private static readonly string[] warDetails =
    {
        "{0} musters the levies and marches on {1}, swearing the war will be short.",
        "For a hundred days the walls of {1} hold, while {0} watches the horizon for relief that never comes.",
        "{0} dies on the field before {1}, and the survivors carry the news home in silence.",
        "Old grudges boil over, and {0} puts {1} to the torch rather than see it surrender.",
    };

    private static readonly string[] collapseHeadlines =
    {
        "Plague sweeps through {1}.",
        "{0}'s rule ends in fire.",
        "{1} is abandoned to the dark.",
        "Famine empties the granaries of {1}.",
    };

    private static readonly string[] collapseDetails =
    {
        "Sickness moves through {1} faster than any army, and {0} can do nothing but watch.",
        "{0}'s own guard turns on them, and what is left of {1} burns for three days.",
        "One by one the families of {1} pack what they can carry and leave {0} to an empty throne.",
        "The harvest fails again, and {0} watches {1} empty out house by house.",
    };

    private static readonly string[] rediscoveryHeadlines =
    {
        "{0} rediscovers the ruins of {1}.",
        "Scholars return to {1}.",
        "{0} restores the old records of {1}.",
        "Wanderers resettle the bones of {1}.",
    };

    private static readonly string[] rediscoveryDetails =
    {
        "Digging through the rubble, {0} finds {1} was greater than any story remembered.",
        "{0} leads the first expedition back to {1} in a generation, cataloguing what the years spared.",
        "{0} pieces together {1}'s lost archives from fragments and half-true songs.",
        "New roofs rise over old foundations as {0} calls the wanderers home to {1}.",
    };

    /// <summary>Generates a deterministic history for the given seed and era count.</summary>
    public static GeneratedHistory Generate(int seed, int eraCount = 5)
    {
        var rng = new System.Random(seed);
        var names = new NameGenerator(rng);

        var history = new GeneratedHistory { seed = seed };

        string homePlace = names.PlaceName();
        int year = StartYear;

        for (int i = 0; i < eraCount; i++)
        {
            EraTone tone = toneOrder[i % toneOrder.Length];

            // Occasionally introduce a new place after the founding era, for variety.
            if (i > 0 && rng.Next(3) == 0)
                homePlace = names.PlaceName();

            int eraLength = MinEraLength + rng.Next(MaxEraLength - MinEraLength + 1);
            int eraStart = year;
            int eraEnd = eraStart + eraLength;

            HistoricalFigure figure = GenerateFigure(names, rng, tone, eraStart);
            history.figures.Add(figure);

            var era = new HistoricalEra
            {
                name = BuildEraName(tone, homePlace),
                startYear = eraStart,
                endYear = eraEnd,
                tone = tone,
            };

            BuildEvents(era, names, rng, figure, homePlace);
            history.eras.Add(era);

            year = eraEnd + 1;
        }

        return history;
    }

    private static HistoricalFigure GenerateFigure(NameGenerator names, System.Random rng, EraTone tone, int eraStart)
    {
        int birthYear = eraStart - (10 + rng.Next(20));
        int lifespan = 40 + rng.Next(30);

        return new HistoricalFigure
        {
            name = $"{names.PersonName()} {names.EpithetTitle()}",
            title = FigureTitleFor(tone),
            birthYear = birthYear,
            deathYear = birthYear + lifespan,
        };
    }

    private static string FigureTitleFor(EraTone tone)
    {
        switch (tone)
        {
            case EraTone.Founding: return "Founder";
            case EraTone.Golden: return "Archon";
            case EraTone.War: return "Warlord";
            case EraTone.Collapse: return "Regent";
            case EraTone.Rediscovery: return "Scholar";
            default: return "Elder";
        }
    }

    private static string BuildEraName(EraTone tone, string place)
    {
        switch (tone)
        {
            case EraTone.Founding: return $"The Founding of {place}";
            case EraTone.Golden: return $"The Golden Age of {place}";
            case EraTone.War: return $"The {place} Wars";
            case EraTone.Collapse: return $"The Fall of {place}";
            case EraTone.Rediscovery: return $"The Rediscovery of {place}";
            default: return $"The Age of {place}";
        }
    }

    private static void BuildEvents(HistoricalEra era, NameGenerator names, System.Random rng, HistoricalFigure figure, string homePlace)
    {
        int eventCount = MinEventsPerEra + rng.Next(MaxEventsPerEra - MinEventsPerEra + 1);
        int span = era.endYear - era.startYear;

        // Pick eventCount offsets within the era span, then sort so years stay monotonic.
        int[] offsets = new int[eventCount];
        for (int i = 0; i < eventCount; i++)
            offsets[i] = span <= 0 ? 0 : rng.Next(span + 1);
        System.Array.Sort(offsets);

        string figureName = $"{figure.title} {figure.name}";

        for (int i = 0; i < eventCount; i++)
        {
            int year = era.startYear + offsets[i];

            // A secondary place occasionally anchors an event distinct from the era's home place.
            string place = rng.Next(4) == 0 ? names.PlaceName() : homePlace;

            era.events.Add(new HistoricalEvent
            {
                year = year,
                tone = era.tone,
                headline = Headline(era.tone, rng, figureName, place),
                detail = Detail(era.tone, rng, figureName, place),
            });
        }
    }

    private static string Headline(EraTone tone, System.Random rng, string figureName, string place)
    {
        string[] templates = HeadlineTemplatesFor(tone);
        string template = templates[rng.Next(templates.Length)];
        return string.Format(template, figureName, place);
    }

    private static string Detail(EraTone tone, System.Random rng, string figureName, string place)
    {
        string[] templates = DetailTemplatesFor(tone);
        string template = templates[rng.Next(templates.Length)];
        return string.Format(template, figureName, place);
    }

    private static string[] HeadlineTemplatesFor(EraTone tone)
    {
        switch (tone)
        {
            case EraTone.Founding: return foundingHeadlines;
            case EraTone.Golden: return goldenHeadlines;
            case EraTone.War: return warHeadlines;
            case EraTone.Collapse: return collapseHeadlines;
            case EraTone.Rediscovery: return rediscoveryHeadlines;
            default: return foundingHeadlines;
        }
    }

    private static string[] DetailTemplatesFor(EraTone tone)
    {
        switch (tone)
        {
            case EraTone.Founding: return foundingDetails;
            case EraTone.Golden: return goldenDetails;
            case EraTone.War: return warDetails;
            case EraTone.Collapse: return collapseDetails;
            case EraTone.Rediscovery: return rediscoveryDetails;
            default: return foundingDetails;
        }
    }
}
