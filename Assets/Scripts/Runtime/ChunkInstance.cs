using UnityEngine;

public enum ChunkState
{
    Unloaded,
    Loading,
    Ready,
    Active,
    Unloading
}

/// <summary>
/// Lightweight runtime handle for a loaded chunk. Tracks the source config,
/// instantiated root GameObject, and lifecycle state. Not a MonoBehaviour --
/// managed entirely by ShaftStreamingManager.
/// </summary>
public class ChunkInstance
{
    public ChunkConfig Config { get; }
    public GameObject Root { get; private set; }
    public ChunkState State { get; private set; }

    public ChunkInstance(ChunkConfig config)
    {
        Config = config;
        State = ChunkState.Unloaded;
    }

    public void SetRoot(GameObject root)
    {
        Root = root;
        root.SetActive(false);
        State = ChunkState.Ready;
    }

    public void Activate()
    {
        if (Root == null || State == ChunkState.Active) return;
        Root.SetActive(true);
        State = ChunkState.Active;
    }

    public void Deactivate()
    {
        if (Root == null || State != ChunkState.Active) return;
        Root.SetActive(false);
        State = ChunkState.Ready;
    }

    public void Unload()
    {
        State = ChunkState.Unloading;
        if (Root != null)
        {
            Object.Destroy(Root);
            Root = null;
        }
        State = ChunkState.Unloaded;
    }
}
