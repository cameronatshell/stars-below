using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// POC stats screen: displays the six core attributes, level/xp/skill points, and HP for
/// the bound <see cref="CharacterStats"/>. Builds its own uGUI content via
/// <see cref="UIFactory"/> in Awake; call <see cref="Bind"/> to attach a live source.
/// </summary>
public class StatsPanel : UIPanel
{
    private static readonly AttributeType[] AttributeOrder =
    {
        AttributeType.Strength,
        AttributeType.Agility,
        AttributeType.Toughness,
        AttributeType.Intelligence,
        AttributeType.Willpower,
        AttributeType.Ego,
    };

    private CharacterStats stats;
    private bool warnedMissingStats;

    private Text[] attributeLabels;
    private Text levelLabel;
    private Text xpLabel;
    private Text skillPointsLabel;
    private Text healthLabel;

    void Awake()
    {
        GameObject content = UIFactory.CreatePanel(transform, "StatsContent", new Vector2(-700f, 260f), new Vector2(360f, 420f));
        SetRoot(content);

        UIFactory.CreateLabel(content.transform, "STATS", 22);

        attributeLabels = new Text[AttributeOrder.Length];
        for (int i = 0; i < AttributeOrder.Length; i++)
            attributeLabels[i] = UIFactory.CreateLabel(content.transform, $"{AttributeOrder[i]}: -");

        levelLabel = UIFactory.CreateLabel(content.transform, "Level: -");
        xpLabel = UIFactory.CreateLabel(content.transform, "Xp: -");
        skillPointsLabel = UIFactory.CreateLabel(content.transform, "Skill Points: -");
        healthLabel = UIFactory.CreateLabel(content.transform, "HP: -");

        Hide();
    }

    void OnDestroy()
    {
        Unbind();
    }

    /// <summary>Attaches (or detaches, if null) the CharacterStats this panel displays.</summary>
    public void Bind(CharacterStats source)
    {
        Unbind();
        stats = source;

        if (stats != null)
        {
            stats.OnStatsChanged += Refresh;
            stats.OnLevelUp += HandleLevelUp;
        }

        Refresh();
    }

    private void Unbind()
    {
        if (stats == null) return;

        stats.OnStatsChanged -= Refresh;
        stats.OnLevelUp -= HandleLevelUp;
    }

    private void HandleLevelUp(int newLevel)
    {
        Refresh();
    }

    public override void Refresh()
    {
        if (stats == null)
        {
            if (!warnedMissingStats)
            {
                Debug.LogWarning("StatsPanel: no CharacterStats bound; showing placeholder data.", this);
                warnedMissingStats = true;
            }

            for (int i = 0; i < attributeLabels.Length; i++)
                attributeLabels[i].text = $"{AttributeOrder[i]}: (no data)";

            levelLabel.text = "Level: (no data)";
            xpLabel.text = "Xp: (no data)";
            skillPointsLabel.text = "Skill Points: (no data)";
            healthLabel.text = "HP: (no data)";
            return;
        }

        for (int i = 0; i < AttributeOrder.Length; i++)
            attributeLabels[i].text = $"{AttributeOrder[i]}: {stats.GetAttribute(AttributeOrder[i])}";

        levelLabel.text = $"Level: {stats.Level}";
        xpLabel.text = $"Xp: {stats.Xp}";
        skillPointsLabel.text = $"Skill Points: {stats.SkillPoints}";
        healthLabel.text = $"HP: {stats.Health.Current}/{stats.Health.Max}";
    }
}
