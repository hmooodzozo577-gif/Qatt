using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MixingUI : MonoBehaviour
{
    public GameObject panel;
    public Transform ingredientButtonParent;   // HorizontalLayoutGroup
    public Button ingredientButtonPrefab;      // has a child TMP_Text (RTLTextMeshPro) and a child Image named "Icon"
    public TMP_Text sequenceText;
    public TMP_Text resultText;
    public Recipe[] recipes;                   // only the colors made in this level (see the recipe table)

    readonly List<ItemId> sequence = new List<ItemId>();

    void Awake() { panel.SetActive(false); }

    public void Open()
    {
        panel.SetActive(true);
        GameManager.I.SetState(GameState.Mixing);
        sequence.Clear();
        Txt.Set(resultText, Strings.MixOpen);
        Rebuild();
    }

    public void Close()
    {
        panel.SetActive(false);
        GameManager.I.SetState(GameState.Exploration);
    }

    public void Add(ItemId id)
    {
        if (sequence.Count >= 3) return;
        sequence.Add(id);
        AudioManager.Click();
        Rebuild();
    }

    public void ClearBowl()
    {
        sequence.Clear();
        Txt.Set(resultText, Strings.BowlEmptied);
        Rebuild();
    }

    public void Mix()
    {
        var gm = GameManager.I;
        Recipe match = null;
        if (recipes != null)
            foreach (var r in recipes) if (Matches(r)) { match = r; break; }

        if (match == null)
        {
            AudioManager.Wrong();
            Txt.Set(resultText, Strings.MixWrong);
        }
        else if (gm.HasColor(match.result))
        {
            Txt.Set(resultText, Strings.ColorAlreadyMade);   // nothing is used up
        }
        else
        {
            gm.AddColor(match.result);
            foreach (var s in match.steps)
            {
                var d = gm.GetData(s);
                if (d != null && !d.reusable) gm.RemoveItem(s);
            }
            AudioManager.ColorMade();
            Txt.Set(resultText, Strings.ColorMade(match.result));
        }
        sequence.Clear();
        Rebuild();
    }

    bool Matches(Recipe r)
    {
        if (r == null || r.steps == null || r.steps.Length != sequence.Count) return false;
        for (int i = 0; i < sequence.Count; i++)
            if (sequence[i] != r.steps[i]) return false;
        return true;
    }

    void Rebuild()
    {
        var gm = GameManager.I;
        foreach (Transform c in ingredientButtonParent) Destroy(c.gameObject);
        foreach (var id in gm.inventory)
        {
            var data = gm.GetData(id);
            if (data == null || !data.isIngredient) continue;
            var b = Instantiate(ingredientButtonPrefab, ingredientButtonParent);
            Txt.Set(b.GetComponentInChildren<TMP_Text>(), gm.NameOf(id));
            var icon = b.transform.Find("Icon");
            if (icon && icon.TryGetComponent(out Image img)) { img.sprite = data.icon; img.color = data.tint; }
            ItemId captured = id;
            b.onClick.AddListener(() => Add(captured));
        }
        Txt.Set(sequenceText, sequence.Count == 0
            ? Strings.BowlEmptyLabel
            : string.Join(Strings.StepSeparator, sequence.ConvertAll(s => gm.NameOf(s))));
    }
}
