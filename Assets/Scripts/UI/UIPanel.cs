using UnityEngine;

/// <summary>
/// Base class for a self-contained UI screen: a stable wrapper GameObject (this
/// component) that toggles a child "root" GameObject active/inactive to show/hide its
/// visual content, plus a single <see cref="Refresh"/> hook subclasses override to pull
/// live data from whatever they're bound to. Runtime-built subclasses construct their own
/// content (via <see cref="UIFactory"/>) in Awake and call <see cref="SetRoot"/> once.
/// </summary>
public abstract class UIPanel : MonoBehaviour
{
    [Header("Panel Root")]
    [Tooltip("Child GameObject toggled active/inactive by Show/Hide. Runtime-built panels assign this via SetRoot from their own Awake.")]
    [SerializeField] private GameObject root;

    /// <summary>True while this panel's root content is active.</summary>
    public bool IsVisible => root != null && root.activeSelf;

    /// <summary>Assigns the child GameObject that Show/Hide/IsVisible operate on.</summary>
    protected void SetRoot(GameObject content)
    {
        root = content;
    }

    /// <summary>Activates the root content and refreshes displayed data.</summary>
    public void Show()
    {
        SetRootActive(true);
        Refresh();
    }

    /// <summary>Deactivates the root content.</summary>
    public void Hide()
    {
        SetRootActive(false);
    }

    /// <summary>
    /// Toggles the root's active state directly, without forcing a Refresh. Used by panels
    /// whose visibility is driven by an external event rather than a Show/Hide call (e.g.
    /// <see cref="PauseMenuPanel"/> reacting to GameStateManager).
    /// </summary>
    protected void SetRootActive(bool active)
    {
        if (root != null) root.SetActive(active);
    }

    /// <summary>Pulls current data from whatever this panel is bound to and updates its UI.</summary>
    public abstract void Refresh();
}
