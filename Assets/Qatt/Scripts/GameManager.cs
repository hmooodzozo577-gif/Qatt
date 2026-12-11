using System;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager I { get; private set; }

    // Scenes that can be saved and continued, in play order.
    public static readonly string[] LevelScenes = { "Level1_Soudah", "Level2_RijalAlmaa", "Level3_Majlis" };

    const int SaveVersion = 1;
    const string KeyVersion = "SaveVersion", KeyLevel = "LastLevel", KeyInventory = "Inventory",
                 KeyColors = "Colors", KeyLitter = "Litter", KeyBonusHints = "BonusHints";

    public List<ItemData> itemDatabase = new List<ItemData>();
    public readonly List<ItemId> inventory = new List<ItemId>();
    public readonly HashSet<PigmentColor> colors = new HashSet<PigmentColor>();
    public int litterCollected;
    public int bonusHints;

    public ItemId SelectedItem { get; private set; } = ItemId.None;
    public GameState State { get; private set; } = GameState.Exploration;
    public event Action Changed;

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
        DontDestroyOnLoad(gameObject);
    }

    public ItemData GetData(ItemId id) => itemDatabase.Find(d => d != null && d.id == id);

    // Player-facing item name. Always Arabic: never falls back to the enum name.
    public string NameOf(ItemId id) => Strings.ItemName(id);

    public bool HasItem(ItemId id) => inventory.Contains(id);
    public void AddItem(ItemId id) { if (id != ItemId.None && !inventory.Contains(id)) inventory.Add(id); Changed?.Invoke(); }
    public void RemoveItem(ItemId id) { inventory.Remove(id); if (SelectedItem == id) SelectedItem = ItemId.None; Changed?.Invoke(); }
    public void Select(ItemId id) { SelectedItem = SelectedItem == id ? ItemId.None : id; Changed?.Invoke(); }
    public void ClearSelection() { if (SelectedItem == ItemId.None) return; SelectedItem = ItemId.None; Changed?.Invoke(); }

    public bool HasColor(PigmentColor c) => colors.Contains(c);
    public void AddColor(PigmentColor c) { colors.Add(c); Changed?.Invoke(); }

    public void SetState(GameState s) => State = s;

    public void AddLitter()
    {
        litterCollected++;
        if (litterCollected % 3 == 0) bonusHints++;
        Changed?.Invoke();
    }

    public void ResetProgress()
    {
        inventory.Clear(); colors.Clear();
        litterCollected = 0; bonusHints = 0;
        SelectedItem = ItemId.None; State = GameState.Exploration;
        Changed?.Invoke();
    }

    // ---------- Save model: one snapshot, written when a level starts ----------
    // LevelManager.Start calls Save(sceneName). "Continue" reloads that level from its start
    // with the bag, colors, litter count and bonus hints the player had when it began.
    // Progress made inside a level (items picked up, puzzles solved) is not saved.

    public void Save(string sceneName)
    {
        if (Array.IndexOf(LevelScenes, sceneName) < 0) return;   // only real levels are saved
        PlayerPrefs.SetInt(KeyVersion, SaveVersion);
        PlayerPrefs.SetString(KeyLevel, sceneName);
        PlayerPrefs.SetString(KeyInventory, string.Join(",", inventory));
        PlayerPrefs.SetString(KeyColors, string.Join(",", colors));
        PlayerPrefs.SetInt(KeyLitter, litterCollected);
        PlayerPrefs.SetInt(KeyBonusHints, bonusHints);
        PlayerPrefs.Save();
    }

    // The saved level, or null when there is no save or it is from another version or names an unknown scene.
    public static string SavedLevel()
    {
        if (PlayerPrefs.GetInt(KeyVersion, 0) != SaveVersion) return null;
        string level = PlayerPrefs.GetString(KeyLevel, "");
        return Array.IndexOf(LevelScenes, level) >= 0 ? level : null;
    }

    public static bool HasValidSave() => SavedLevel() != null;

    public static void DeleteSave()
    {
        foreach (var k in new[] { KeyVersion, KeyLevel, KeyInventory, KeyColors, KeyLitter, KeyBonusHints })
            PlayerPrefs.DeleteKey(k);
        PlayerPrefs.Save();
    }

    // Restores the snapshot. Unknown or duplicate entries are skipped; an invalid save is deleted.
    public bool LoadSave(out string level)
    {
        level = SavedLevel();
        if (level == null) { DeleteSave(); return false; }
        ResetProgress();
        foreach (var s in PlayerPrefs.GetString(KeyInventory, "").Split(','))
            if (Enum.TryParse(s, out ItemId id) && Enum.IsDefined(typeof(ItemId), id) && id != ItemId.None && !inventory.Contains(id))
                inventory.Add(id);
        foreach (var s in PlayerPrefs.GetString(KeyColors, "").Split(','))
            if (Enum.TryParse(s, out PigmentColor c) && Enum.IsDefined(typeof(PigmentColor), c))
                colors.Add(c);
        litterCollected = Mathf.Max(0, PlayerPrefs.GetInt(KeyLitter, 0));
        bonusHints = Mathf.Max(0, PlayerPrefs.GetInt(KeyBonusHints, 0));
        Changed?.Invoke();
        return true;
    }
}
