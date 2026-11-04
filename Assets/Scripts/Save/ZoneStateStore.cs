using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Placeholder store for per-zone runtime state (e.g. cleared rooms, opened doors,
/// destroyed props), keyed by an arbitrary zoneId with each zone's own state kept
/// as an opaque JSON blob so individual zone systems can define their own shape
/// without this store needing to know it. Participates in <see cref="SaveManager"/>
/// like any other <see cref="ISaveable"/>, demonstrating the intended zone-to-disk
/// persistence path even though no zone system writes through it yet.
/// </summary>
public class ZoneStateStore : MonoBehaviour, ISaveable
{
    public static ZoneStateStore Instance { get; private set; }

    private readonly Dictionary<string, string> zoneStates = new Dictionary<string, string>();

    public string SaveKey => "ZoneStateStore";

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    void OnEnable()
    {
        if (SaveManager.Instance != null)
            SaveManager.Instance.Register(this);
    }

    void OnDisable()
    {
        if (SaveManager.Instance != null)
            SaveManager.Instance.Unregister(this);
    }

    /// <summary>Stores (or overwrites) the opaque state blob for a zone.</summary>
    public void SetZoneState(string zoneId, string json)
    {
        if (string.IsNullOrEmpty(zoneId)) return;

        zoneStates[zoneId] = json;
    }

    /// <summary>Returns the stored state blob for a zone, or null if none has been set.</summary>
    public string GetZoneState(string zoneId)
    {
        return zoneStates.TryGetValue(zoneId, out string json) ? json : null;
    }

    /// <summary>Captures every zone's id and opaque state blob.</summary>
    public string CaptureState()
    {
        var data = new ZoneStateData { zones = new List<ZoneEntry>() };

        foreach (KeyValuePair<string, string> pair in zoneStates)
            data.zones.Add(new ZoneEntry { zoneId = pair.Key, state = pair.Value });

        return JsonUtility.ToJson(data);
    }

    /// <summary>Replaces all zone state with the entries captured in <paramref name="state"/>.</summary>
    public void RestoreState(string state)
    {
        zoneStates.Clear();
        if (string.IsNullOrEmpty(state)) return;

        ZoneStateData data = JsonUtility.FromJson<ZoneStateData>(state);
        if (data?.zones == null) return;

        for (int i = 0; i < data.zones.Count; i++)
            zoneStates[data.zones[i].zoneId] = data.zones[i].state;
    }

    [Serializable]
    private class ZoneEntry
    {
        public string zoneId;
        public string state;
    }

    [Serializable]
    private class ZoneStateData
    {
        public List<ZoneEntry> zones;
    }
}
