using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// POC equipment screen: one row per non-<see cref="EquipmentSlot.None"/> slot showing the
/// slot name and its currently equipped item's display name, or "(empty)". Rebuilds its
/// row list on every Refresh.
/// </summary>
public class EquipmentPanel : UIPanel
{
    private static readonly EquipmentSlot[] Slots =
    {
        EquipmentSlot.Head,
        EquipmentSlot.Body,
        EquipmentSlot.MainHand,
        EquipmentSlot.OffHand,
        EquipmentSlot.Accessory,
    };

    private Equipment equipment;
    private Transform listRoot;
    private bool warnedMissingEquipment;

    void Awake()
    {
        GameObject content = UIFactory.CreatePanel(transform, "EquipmentContent", new Vector2(700f, -260f), new Vector2(360f, 260f));
        SetRoot(content);

        UIFactory.CreateLabel(content.transform, "EQUIPMENT", 22);

        var listGo = new GameObject("SlotList", typeof(RectTransform));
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

    void OnDestroy()
    {
        Unbind();
    }

    /// <summary>Attaches (or detaches, if null) the Equipment this panel displays.</summary>
    public void Bind(Equipment source)
    {
        Unbind();
        equipment = source;

        if (equipment != null)
            equipment.OnEquipmentChanged += Refresh;

        Refresh();
    }

    private void Unbind()
    {
        if (equipment == null) return;
        equipment.OnEquipmentChanged -= Refresh;
    }

    public override void Refresh()
    {
        for (int i = listRoot.childCount - 1; i >= 0; i--)
            Destroy(listRoot.GetChild(i).gameObject);

        if (equipment == null)
        {
            if (!warnedMissingEquipment)
            {
                Debug.LogWarning("EquipmentPanel: no Equipment bound; showing placeholder data.", this);
                warnedMissingEquipment = true;
            }

            UIFactory.CreateLabel(listRoot, "(no data)");
            return;
        }

        for (int i = 0; i < Slots.Length; i++)
        {
            EquipmentSlot slot = Slots[i];
            ItemInstance item = equipment.GetEquipped(slot);
            string name = item?.Definition != null ? item.Definition.displayName : "(empty)";
            UIFactory.CreateLabel(listRoot, $"{slot}: {name}");
        }
    }
}
