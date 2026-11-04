using UnityEngine;

/// <summary>
/// Minimal POC settings stub: a master-volume slider driving AudioListener.volume and a
/// fullscreen toggle driving Screen.fullScreen. Intentionally has no persistence — values
/// reset to engine defaults each session; save/load wiring is out of scope for this POC.
/// </summary>
public class SettingsPanel : UIPanel
{
    void Awake()
    {
        GameObject content = UIFactory.CreatePanel(transform, "SettingsContent", Vector2.zero, new Vector2(360f, 220f));
        SetRoot(content);

        UIFactory.CreateLabel(content.transform, "SETTINGS", 24);

        GameObject volumeRow = UIFactory.CreateRow(content.transform, "VolumeRow");
        UIFactory.CreateLabel(volumeRow.transform, "Volume", 18);
        UIFactory.CreateSlider(volumeRow.transform, AudioListener.volume, HandleVolumeChanged);

        GameObject fullscreenRow = UIFactory.CreateRow(content.transform, "FullscreenRow");
        UIFactory.CreateLabel(fullscreenRow.transform, "Fullscreen", 18);
        UIFactory.CreateToggle(fullscreenRow.transform, Screen.fullScreen, HandleFullscreenChanged);

        UIFactory.CreateButton(content.transform, "Close", Hide);

        Hide();
    }

    private void HandleVolumeChanged(float value)
    {
        AudioListener.volume = value;
    }

    private void HandleFullscreenChanged(bool value)
    {
        Screen.fullScreen = value;
    }

    /// <summary>No live external data source to pull from — the controls already reflect their own state.</summary>
    public override void Refresh()
    {
    }
}
