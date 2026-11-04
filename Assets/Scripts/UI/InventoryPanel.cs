using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// POC inventory screen: lists each stack in the bound <see cref="Inventory"/> as
/// "displayName x quantity". Rebuilds its row list on every Refresh — simple and adequate
/// for a POC's inventory scale.
/// </summary>
public class InventoryPanel : UIPanel
{
    private Inventory inventory;
    private Transform listRoot;
    private bool warnedMissingInventory;

    void Awake()
    {
        GameObject content = UIFactory.CreatePanel(transform, "InventoryContent", new Vector2(-700f, -260f), new Vector2(360f, 340f));
        SetRoot(content);

        UIFactory.CreateLabel(content.transform, "INVENTORY", 22);

        var listGo = new GameObject("ItemList", typeof(RectTransform));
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

    /// <summary>Attaches (or detaches, if null) the Inventory this panel displays.</summary>
    public void Bind(Inventory source)
    {
        Unbind();
        inventory = source;

        if (inventory != null)
            inventory.OnInventoryChanged += Refresh;

        Refresh();
    }

    private void Unbind()
    {
        if (inventory == null) return;
        inventory.OnInventoryChanged -= Refresh;
    }

    public override void Refresh()
    {
        for (int i = listRoot.childCount - 1; i >= 0; i--)
            Destroy(listRoot.GetChild(i).gameObject);

        if (inventory == null)
        {
            if (!warnedMissingInventory)
            {
                Debug.LogWarning("InventoryPanel: no Inventory bound; showing placeholder data.", this);
                warnedMissingInventory = true;
            }

            UIFactory.CreateLabel(listRoot, "(no data)");
            return;
        }

        if (inventory.Items.Count == 0)
        {
            UIFactory.CreateLabel(listRoot, "(empty)");
            return;
        }

        for (int i = 0; i < inventory.Items.Count; i++)
        {
            ItemInstance stack = inventory.Items[i];
            string name = stack.Definition != null ? stack.Definition.displayName : "(unknown item)";
            UIFactory.CreateLabel(listRoot, $"{name} x{stack.Quantity}");
        }
    }
}
