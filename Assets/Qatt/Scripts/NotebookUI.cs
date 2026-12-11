using TMPro;
using UnityEngine;

// Recipes + hints. The first 2 hints of a level are free; each further hint costs one bonus hint,
// earned by collecting 3 pieces of litter. The count of hints shown restarts when the level is (re)loaded.
public class NotebookUI : MonoBehaviour
{
    public GameObject panel;
    public TMP_Text recipesText;
    public TMP_Text hintText;
    [TextArea(6, 12)] public string recipes = Strings.NotebookRecipes;
    public int freeHints = 2;

    int shown;
    GameState previous;

    void Awake() { panel.SetActive(false); }

    string[] Hints => LevelManager.I != null && LevelManager.I.hints != null ? LevelManager.I.hints : new string[0];

    // "الدفتر" button. The "تلميح" button calls Open() and then NextHint().
    public void Open()
    {
        if (!panel.activeSelf) previous = GameManager.I.State;   // can be opened over the mixing bowl
        panel.SetActive(true);
        GameManager.I.SetState(GameState.Notebook);
        Txt.Set(recipesText, recipes);
        Txt.Set(hintText, shown == 0 ? Strings.HintPrompt : Hints[shown - 1]);
    }

    public void NextHint()
    {
        var hints = Hints;
        if (shown >= hints.Length) { Txt.Set(hintText, Strings.NoMoreHints); return; }
        if (shown >= freeHints)
        {
            if (GameManager.I.bonusHints <= 0) { Txt.Set(hintText, Strings.HintLocked); return; }
            GameManager.I.bonusHints--;
        }
        shown++;
        Txt.Set(hintText, hints[shown - 1]);
    }

    public void Close()
    {
        panel.SetActive(false);
        GameManager.I.SetState(previous == GameState.Notebook ? GameState.Exploration : previous);
    }
}
