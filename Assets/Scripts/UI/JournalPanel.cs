using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// POC quest journal: lists every quest <see cref="QuestLog"/> reports Active, with title,
/// status, and per-objective completion checks. QuestLog only tracks runtime progress and
/// deliberately doesn't expose quest content, so this panel needs its own
/// <see cref="QuestDatabase"/> reference to resolve titles/objective text. Rebuilds its
/// list of quest rows on every Refresh — simple and adequate for a POC's quest-list scale.
/// </summary>
public class JournalPanel : UIPanel
{
    [Header("Configuration")]
    [Tooltip("Database used to resolve titles/objectives for the quest ids QuestLog tracks. Typically assigned by UIManager (see Devolve/Create UI Manager) rather than by hand.")]
    [SerializeField] private QuestDatabase questDatabase;

    private QuestLog questLog;
    private Transform listRoot;
    private bool warnedMissingQuestLog;
    private bool warnedMissingDatabase;

    void Awake()
    {
        GameObject content = UIFactory.CreatePanel(transform, "JournalContent", new Vector2(700f, 260f), new Vector2(420f, 420f));
        SetRoot(content);

        UIFactory.CreateLabel(content.transform, "JOURNAL", 22);

        var listGo = new GameObject("QuestList", typeof(RectTransform));
        listGo.transform.SetParent(content.transform, false);
        var layout = listGo.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 4f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        listRoot = listGo.transform;

        Hide();
    }

    void Start()
    {
        // QuestLog is a DontDestroyOnLoad singleton set up in its own Awake; resolving it
        // here (rather than in this panel's Awake) guarantees that Awake has already run.
        questLog = QuestLog.Instance;
        if (questLog != null)
        {
            questLog.OnQuestStarted += HandleQuestEvent;
            questLog.OnQuestUpdated += HandleQuestEvent;
            questLog.OnQuestCompleted += HandleQuestEvent;
            questLog.OnQuestFailed += HandleQuestEvent;
        }

        Refresh();
    }

    void OnDestroy()
    {
        if (questLog == null) return;

        questLog.OnQuestStarted -= HandleQuestEvent;
        questLog.OnQuestUpdated -= HandleQuestEvent;
        questLog.OnQuestCompleted -= HandleQuestEvent;
        questLog.OnQuestFailed -= HandleQuestEvent;
    }

    /// <summary>Assigns the QuestDatabase used to resolve quest content. Safe to call before Start.</summary>
    public void SetQuestDatabase(QuestDatabase database)
    {
        questDatabase = database;
    }

    private void HandleQuestEvent(string questId)
    {
        Refresh();
    }

    public override void Refresh()
    {
        for (int i = listRoot.childCount - 1; i >= 0; i--)
            Destroy(listRoot.GetChild(i).gameObject);

        if (questLog == null)
        {
            if (!warnedMissingQuestLog)
            {
                Debug.LogWarning("JournalPanel: no QuestLog in the scene; showing placeholder data.", this);
                warnedMissingQuestLog = true;
            }

            UIFactory.CreateLabel(listRoot, "(no data)");
            return;
        }

        if (questDatabase == null)
        {
            if (!warnedMissingDatabase)
            {
                Debug.LogWarning("JournalPanel: no QuestDatabase assigned; cannot resolve quest titles/objectives.", this);
                warnedMissingDatabase = true;
            }

            UIFactory.CreateLabel(listRoot, "(no data)");
            return;
        }

        bool any = false;
        foreach (string questId in questLog.GetActiveQuestIds())
        {
            any = true;

            if (!questDatabase.TryGetQuest(questId, out QuestDefinition definition))
            {
                UIFactory.CreateLabel(listRoot, $"{questId} (unknown quest)");
                continue;
            }

            QuestStatus status = questLog.GetStatus(questId);
            UIFactory.CreateLabel(listRoot, $"{definition.title} [{status}]", 18);

            if (definition.objectives == null) continue;

            for (int i = 0; i < definition.objectives.Length; i++)
            {
                QuestObjective objective = definition.objectives[i];
                bool complete = questLog.IsObjectiveComplete(questId, objective.objectiveId);
                UIFactory.CreateLabel(listRoot, $"  [{(complete ? "x" : " ")}] {objective.description}", 16);
            }
        }

        if (!any)
            UIFactory.CreateLabel(listRoot, "(no active quests)");
    }
}
