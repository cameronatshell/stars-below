using UnityEngine;

[System.Serializable]
public struct QuestObjective
{
    [Tooltip("Stable identifier for this objective within the quest (e.g. 'obj_1').")]
    public string objectiveId;

    [Tooltip("Player-facing description of what needs to be done.")]
    public string description;
}

[CreateAssetMenu(fileName = "Quest", menuName = "Devolve/Quest Definition")]
public class QuestDefinition : ScriptableObject
{
    [Tooltip("Stable unique identifier for this quest (e.g. 'quest_01'). Referenced by journal UI and narrative systems.")]
    public string questId;

    [Tooltip("Player-facing quest title.")]
    public string title;

    [TextArea]
    [Tooltip("Player-facing quest description / flavor text.")]
    public string description;

    [Tooltip("Ordered objectives required to complete this quest.")]
    public QuestObjective[] objectives;

    [TextArea]
    [Tooltip("Player-facing summary of rewards granted on completion.")]
    public string rewardSummary;
}
