using System.IO;
using UnityEditor;
using UnityEngine;

public static class ItemAssetGenerator
{
    const string Dir = "Assets/Qatt/Data/Items";

    [MenuItem("Qatt/2 Generate Item Assets")]
    public static void Generate()
    {
        Directory.CreateDirectory(Dir);
        AssetDatabase.Refresh();
        Make(ItemId.Branch,   "Square",  "#7A5230", false, false);
        Make(ItemId.Gum,      "Circle",  "#E8C77A", true,  true);
        Make(ItemId.Water,    "Circle",  "#5AA3C8", true,  true);
        Make(ItemId.Ochre,    "Circle",  "#A8432F", true,  false);
        Make(ItemId.Charcoal, "Diamond", "#2B2B2B", true,  false);
        Make(ItemId.Turmeric, "Circle",  "#E1A800", true,  false);
        Make(ItemId.Indigo,   "Square",  "#2C3E9E", true,  false);
        Make(ItemId.Alfalfa,  "Triangle","#4C9A4C", true,  false);
        Make(ItemId.Key,      "Diamond", "#C9A227", false, false);
        AssetDatabase.SaveAssets();
    }

    // Asset files are named after the enum (Branch.asset ...); the names and descriptions the player sees are Arabic.
    static void Make(ItemId id, string shape, string hex, bool ingredient, bool reusable)
    {
        string path = $"{Dir}/{id}.asset";
        var item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (item == null) { item = ScriptableObject.CreateInstance<ItemData>(); AssetDatabase.CreateAsset(item, path); }
        item.id = id;
        item.displayName = Strings.ItemName(id);
        // A final icon (Art/Final/Items/<id>.png, Asset_Handoff.md) replaces the tinted placeholder shape.
        var final = AssetDatabase.LoadAssetAtPath<Sprite>($"{QattAssetImporter.FinalArtDir}/Items/{id}.png");
        item.icon = final ? final : AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Qatt/Art/Shapes/{shape}.png");
        if (final) item.tint = Color.white;
        else ColorUtility.TryParseHtmlString(hex, out item.tint);
        item.isIngredient = ingredient;
        item.reusable = reusable;
        item.description = Strings.ItemDescription(id);
        EditorUtility.SetDirty(item);
    }
}
