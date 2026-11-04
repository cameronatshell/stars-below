using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Central save/load coordinator. Registered <see cref="ISaveable"/>s are captured
/// into a single JSON file per slot under <see cref="Application.persistentDataPath"/>
/// and, on load, matched back to whichever saveables are currently registered by
/// their <see cref="ISaveable.SaveKey"/>. A saveable that isn't registered at load
/// time (e.g. its GameObject hasn't loaded yet) is simply skipped with a warning —
/// there's no retry/deferred-apply mechanism in this POC.
/// </summary>
public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    /// <summary>Fires after <see cref="SaveGame"/> successfully writes a save file.</summary>
    public event Action OnSaved;

    /// <summary>Fires after <see cref="LoadGame"/> successfully reads and applies a save file.</summary>
    public event Action OnLoaded;

    private readonly Dictionary<string, ISaveable> saveables = new Dictionary<string, ISaveable>();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.f5Key.wasPressedThisFrame)
            SaveGame();

        if (Keyboard.current.f9Key.wasPressedThisFrame)
        {
            bool loaded = LoadGame();
            Debug.Log(loaded ? "SaveManager: F9 load succeeded." : "SaveManager: F9 load failed.");
        }
    }

    /// <summary>Registers a saveable to be captured on <see cref="SaveGame"/> and restored on <see cref="LoadGame"/>, keyed by its SaveKey.</summary>
    public void Register(ISaveable saveable)
    {
        if (saveable == null) return;

        saveables[saveable.SaveKey] = saveable;
    }

    /// <summary>Unregisters a previously registered saveable. No-op if it isn't currently registered under its key.</summary>
    public void Unregister(ISaveable saveable)
    {
        if (saveable == null) return;

        if (saveables.TryGetValue(saveable.SaveKey, out ISaveable existing) && existing == saveable)
            saveables.Remove(saveable.SaveKey);
    }

    /// <summary>
    /// Captures every registered saveable's state and writes it as JSON to
    /// Application.persistentDataPath/{slot}.json, overwriting any existing file
    /// for that slot.
    /// </summary>
    public void SaveGame(string slot = "slot0")
    {
        var file = new SaveFile { entries = new List<Entry>() };

        foreach (KeyValuePair<string, ISaveable> pair in saveables)
            file.entries.Add(new Entry { key = pair.Key, json = pair.Value.CaptureState() });

        File.WriteAllText(GetSavePath(slot), JsonUtility.ToJson(file, true));

        Debug.Log($"SaveManager: saved {file.entries.Count} entries to slot \"{slot}\".");
        OnSaved?.Invoke();
    }

    /// <summary>
    /// Reads the given slot's save file (if any) and calls <see cref="ISaveable.RestoreState"/>
    /// on every currently registered saveable whose SaveKey matches an entry. Entries with no
    /// matching registered saveable are skipped with a warning. Returns false if the slot has
    /// no save file or its contents fail to parse.
    /// </summary>
    public bool LoadGame(string slot = "slot0")
    {
        string path = GetSavePath(slot);
        if (!File.Exists(path))
        {
            Debug.LogWarning($"SaveManager: no save file for slot \"{slot}\".");
            return false;
        }

        SaveFile file = JsonUtility.FromJson<SaveFile>(File.ReadAllText(path));
        if (file?.entries == null)
        {
            Debug.LogWarning($"SaveManager: save file for slot \"{slot}\" is empty or malformed.");
            return false;
        }

        int restored = 0;
        for (int i = 0; i < file.entries.Count; i++)
        {
            Entry entry = file.entries[i];
            if (saveables.TryGetValue(entry.key, out ISaveable saveable))
            {
                saveable.RestoreState(entry.json);
                restored++;
            }
            else
            {
                Debug.LogWarning($"SaveManager: save entry \"{entry.key}\" has no matching registered saveable; skipped.");
            }
        }

        Debug.Log($"SaveManager: loaded {restored}/{file.entries.Count} entries from slot \"{slot}\".");
        OnLoaded?.Invoke();
        return true;
    }

    /// <summary>Returns true if a save file exists for the given slot.</summary>
    public bool HasSave(string slot = "slot0")
    {
        return File.Exists(GetSavePath(slot));
    }

    /// <summary>Deletes the save file for the given slot, if one exists.</summary>
    public void DeleteSave(string slot = "slot0")
    {
        string path = GetSavePath(slot);
        if (File.Exists(path))
            File.Delete(path);
    }

    static string GetSavePath(string slot)
    {
        return Path.Combine(Application.persistentDataPath, $"{slot}.json");
    }

    /// <summary>Top-level container written to disk: one entry per registered saveable.</summary>
    [Serializable]
    private class SaveFile
    {
        public List<Entry> entries;
    }

    /// <summary>A single saveable's captured state, keyed by its SaveKey.</summary>
    [Serializable]
    private class Entry
    {
        public string key;
        public string json;
    }
}
