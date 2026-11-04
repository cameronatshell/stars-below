using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Adapts an <see cref="Equipment"/> to <see cref="ISaveable"/> by capturing every
/// equipped slot as a slot/itemId/quantity triple and resolving itemIds back to
/// <see cref="ItemDefinition"/>s through <see cref="itemDatabase"/> on restore.
/// Restore clears all equipped slots first via <see cref="Equipment.Clear"/> so the
/// result is an exact match for the saved loadout. itemIds that no longer exist in
/// <see cref="itemDatabase"/> are skipped with a warning.
/// </summary>
[RequireComponent(typeof(Equipment))]
public class EquipmentSaveable : MonoBehaviour, ISaveable
{
    [Header("Configuration")]
    [Tooltip("Database used to resolve saved itemIds back to ItemDefinitions on restore.")]
    [SerializeField] private ItemDatabase itemDatabase;

    private Equipment equipment;

    public string SaveKey => "Equipment";

    void Awake()
    {
        equipment = GetComponent<Equipment>();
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

    /// <summary>Captures every equipped slot as {slot, itemId, quantity}.</summary>
    public string CaptureState()
    {
        var data = new EquipmentData { items = new List<EquipmentEntry>() };

        foreach (KeyValuePair<EquipmentSlot, ItemInstance> entry in equipment.Equipped)
        {
            data.items.Add(new EquipmentEntry
            {
                slot = entry.Key,
                itemId = entry.Value.Definition.itemId,
                quantity = entry.Value.Quantity,
            });
        }

        return JsonUtility.ToJson(data);
    }

    /// <summary>
    /// Restores the loadout exactly: clears all equipped slots via
    /// <see cref="Equipment.Clear"/>, then looks up each saved itemId in
    /// <see cref="itemDatabase"/> and re-equips it via <see cref="Equipment.Equip"/>.
    /// </summary>
    public void RestoreState(string state)
    {
        if (string.IsNullOrEmpty(state)) return;

        if (itemDatabase == null)
        {
            Debug.LogWarning("EquipmentSaveable: no ItemDatabase assigned; cannot restore.", this);
            return;
        }

        EquipmentData data = JsonUtility.FromJson<EquipmentData>(state);
        if (data?.items == null) return;

        equipment.Clear();

        for (int i = 0; i < data.items.Count; i++)
        {
            EquipmentEntry entry = data.items[i];
            if (itemDatabase.TryGetItem(entry.itemId, out ItemDefinition def))
                equipment.Equip(new ItemInstance(def, entry.quantity));
            else
                Debug.LogWarning($"EquipmentSaveable: unknown itemId \"{entry.itemId}\" in save data; skipped.", this);
        }
    }

    [Serializable]
    private class EquipmentEntry
    {
        public EquipmentSlot slot;
        public string itemId;
        public int quantity;
    }

    [Serializable]
    private class EquipmentData
    {
        public List<EquipmentEntry> items;
    }
}
