using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Adapts an <see cref="Inventory"/> to <see cref="ISaveable"/> by capturing every
/// stack as an itemId/quantity pair and resolving itemIds back to
/// <see cref="ItemDefinition"/>s through <see cref="itemDatabase"/> on restore.
/// Restore clears the inventory first via <see cref="Inventory.Clear"/> so the
/// result is an exact match for the saved contents, not an addition on top of
/// whatever the inventory already held. itemIds that no longer exist in
/// <see cref="itemDatabase"/> are skipped with a warning.
/// </summary>
[RequireComponent(typeof(Inventory))]
public class InventorySaveable : MonoBehaviour, ISaveable
{
    [Header("Configuration")]
    [Tooltip("Database used to resolve saved itemIds back to ItemDefinitions on restore.")]
    [SerializeField] private ItemDatabase itemDatabase;

    private Inventory inventory;

    public string SaveKey => "Inventory";

    void Awake()
    {
        inventory = GetComponent<Inventory>();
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

    /// <summary>Captures every current stack as {itemId, quantity}.</summary>
    public string CaptureState()
    {
        var data = new InventoryData { items = new List<ItemEntry>() };

        IReadOnlyList<ItemInstance> stacks = inventory.Items;
        for (int i = 0; i < stacks.Count; i++)
            data.items.Add(new ItemEntry { itemId = stacks[i].Definition.itemId, quantity = stacks[i].Quantity });

        return JsonUtility.ToJson(data);
    }

    /// <summary>
    /// Restores stacks exactly: clears the inventory via <see cref="Inventory.Clear"/>,
    /// then looks up each saved itemId in <see cref="itemDatabase"/> and adds it back
    /// via <see cref="Inventory.AddItem"/>.
    /// </summary>
    public void RestoreState(string state)
    {
        if (string.IsNullOrEmpty(state)) return;

        if (itemDatabase == null)
        {
            Debug.LogWarning("InventorySaveable: no ItemDatabase assigned; cannot restore.", this);
            return;
        }

        InventoryData data = JsonUtility.FromJson<InventoryData>(state);
        if (data?.items == null) return;

        inventory.Clear();

        for (int i = 0; i < data.items.Count; i++)
        {
            ItemEntry entry = data.items[i];
            if (itemDatabase.TryGetItem(entry.itemId, out ItemDefinition def))
                inventory.AddItem(def, entry.quantity);
            else
                Debug.LogWarning($"InventorySaveable: unknown itemId \"{entry.itemId}\" in save data; skipped.", this);
        }
    }

    [Serializable]
    private class ItemEntry
    {
        public string itemId;
        public int quantity;
    }

    [Serializable]
    private class InventoryData
    {
        public List<ItemEntry> items;
    }
}
