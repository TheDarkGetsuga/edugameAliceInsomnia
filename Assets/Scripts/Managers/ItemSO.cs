using UnityEngine;

public enum ItemTypeSO
{
    Weapon,
    Potion,
    QuestItem,
    Currency
}

[CreateAssetMenu(fileName = "NewItem", menuName = "Inventory/Item")]
public class ItemSO : ScriptableObject
{
    [Header("Basic Item Info")]
    [Tooltip("Unique ID for saving/loading. Must be unique across all items.")]
    public string itemID;

    [Tooltip("Name shown in UI")]
    public string displayName;

    [Tooltip("Description of the item.")]
    [TextArea(2, 5)]
    public string description;

    [Tooltip("The type of this item (Weapon, Potion, QuestItem, Currency).")]
    public ItemTypeSO itemType;

    [Header("General Item Data")]
    [Tooltip("Maximum stack size allowed in the inventory.")]
    public int maxStack = 1;

    [Space(10)]
    [Header("Shop Data")]
    [Tooltip("The price shops sell this item for.")]
    public int buyingPrice = 0;

    [Tooltip("The price shops will pay for this item.")]
    public int sellingPrice = 0;

    [Tooltip("Whether this item can be sold to shops.")]
    public bool canBeSold = true;

    // ---------------- Weapon Fields ----------------
    [Header("Weapon Stats (only if ItemType = Weapon)")]
    [Tooltip("Base attack damage of this weapon.")]
    public int baseDamage = 0;

    [Tooltip("Max soul charge (only relevant for weapons that use soul charge).")]
    public int maxSoulCharge = 0;

    // ---------------- Quest Item Fields ----------------
    [Header("Quest Item Data (only if ItemType = QuestItem)")]
    [Tooltip("ID of the quest this item is tied to.")]
    public string questID;
}
