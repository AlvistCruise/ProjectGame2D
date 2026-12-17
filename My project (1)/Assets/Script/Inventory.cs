using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[Serializable]
public struct InventorySlotData
{
    public string itemName;
    public int count;
}

public class Inventory : MonoBehaviour
{
    public GameObject slotPrefab;
    public const int number = 5;

    Image[] itemImage = new Image[number];
    TMP_Text[] countText = new TMP_Text[number];
    GameObject[] slots = new GameObject[number];

    string[] itemNames = new string[number];
    int[] itemCounts = new int[number];

    private readonly Dictionary<string, Sprite> iconCache = new Dictionary<string, Sprite>();

    void Start()
    {
        CreateSlots();

        for (int i = 0; i < number; i++)
        {
            Refresh(i);
        }
    }

    public void CreateSlots()
    {
        if (slots[0] != null) return;

        if (slotPrefab != null)
        {
            for (int i = 0; i < number; i++)
            {
                GameObject newSlot = Instantiate(slotPrefab);
                newSlot.name = "ItemSlot_" + i;
                newSlot.transform.SetParent(gameObject.transform.GetChild(0), false);
                slots[i] = newSlot;
                itemImage[i] = newSlot.transform.GetChild(1).GetComponent<Image>();

                Slot slot = newSlot.GetComponent<Slot>();
                if (slot != null && slot.qtyText != null)
                {
                    countText[i] = slot.qtyText;
                }
                else
                {
                    countText[i] = newSlot.GetComponentInChildren<TMP_Text>(true);
                }
            }
        }
    }

    public void RegisterIcon(string itemName, Sprite icon)
    {
        if (!string.IsNullOrEmpty(itemName) && icon != null)
        {
            iconCache[itemName] = icon;
        }
    }

    public bool AddItem(string itemName, Sprite icon, int amount = 1)
    {
        if (slots[0] == null) return false;

        RegisterIcon(itemName, icon);

        for (int i = 0; i < number; i++)
        {
            if (itemNames[i] == itemName)
            {
                itemCounts[i] += amount;
                Refresh(i);
                return true;
            }
        }

        for (int i = 0; i < number; i++)
        {
            if (string.IsNullOrEmpty(itemNames[i]))
            {
                itemNames[i] = itemName;
                itemCounts[i] = amount;
                itemImage[i].sprite = icon;
                Refresh(i);
                return true;
            }
        }

        return false;
    }

    public bool RemoveItem(string itemName, int amount = 1)
    {
        if (slots[0] == null || string.IsNullOrEmpty(itemName) || amount <= 0) return false;

        for (int i = 0; i < number; i++)
        {
            if (itemNames[i] == itemName && itemCounts[i] >= amount)
            {
                itemCounts[i] -= amount;
                if (itemCounts[i] <= 0)
                {
                    itemNames[i] = string.Empty;
                    itemCounts[i] = 0;
                    if (itemImage[i] != null)
                    {
                        itemImage[i].sprite = null;
                    }
                }
                Refresh(i);
                return true;
            }
        }

        return false;
    }

    public int GetItemCount(string itemName)
    {
        if (string.IsNullOrEmpty(itemName)) return 0;

        for (int i = 0; i < number; i++)
        {
            if (itemNames[i] == itemName)
            {
                return itemCounts[i];
            }
        }
        return 0;
    }

    public InventorySlotData[] ExportSlots()
    {
        InventorySlotData[] result = new InventorySlotData[number];
        for (int i = 0; i < number; i++)
        {
            result[i] = new InventorySlotData
            {
                itemName = itemNames[i] ?? string.Empty,
                count = itemCounts[i]
            };
        }
        return result;
    }

    public void ImportSlots(InventorySlotData[] savedSlots, Func<string, Sprite> iconResolver = null)
    {
        if (slots[0] == null)
        {
            CreateSlots();
        }

        ClearAll();

        if (savedSlots == null) return;

        int limit = Mathf.Min(number, savedSlots.Length);
        for (int i = 0; i < limit; i++)
        {
            string name = savedSlots[i].itemName;
            int count = savedSlots[i].count;

            if (string.IsNullOrEmpty(name) || count <= 0)
            {
                itemNames[i] = string.Empty;
                itemCounts[i] = 0;
                if (itemImage[i] != null) itemImage[i].sprite = null;
            }
            else
            {
                itemNames[i] = name;
                itemCounts[i] = count;

                Sprite icon = null;
                if (!iconCache.TryGetValue(name, out icon) && iconResolver != null)
                {
                    icon = iconResolver(name);
                    RegisterIcon(name, icon);
                }

                if (itemImage[i] != null)
                {
                    itemImage[i].sprite = icon;
                }
            }

            Refresh(i);
        }
    }

    public void ClearAll()
    {
        for (int i = 0; i < number; i++)
        {
            itemNames[i] = string.Empty;
            itemCounts[i] = 0;
            if (itemImage[i] != null)
            {
                itemImage[i].sprite = null;
            }
            Refresh(i);
        }
    }

    void Refresh(int i)
    {
        bool filled = !string.IsNullOrEmpty(itemNames[i]);

        if (itemImage[i] != null)
        {
            itemImage[i].enabled = filled;
        }

        if (countText[i] != null)
        {
            countText[i].text = filled ? itemCounts[i].ToString() : "";
        }
    }
}
