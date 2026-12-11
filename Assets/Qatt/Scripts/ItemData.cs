using UnityEngine;

[CreateAssetMenu(menuName = "Qatt/Item")]
public class ItemData : ScriptableObject
{
    public ItemId id;
    public string displayName;           // Arabic, filled from Strings.ItemName by ItemAssetGenerator
    public Sprite icon;
    public Color tint = Color.white;
    public bool isIngredient;
    public bool reusable;
    [TextArea] public string description;
}
