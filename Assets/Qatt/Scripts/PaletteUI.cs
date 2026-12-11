using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PaletteUI : MonoBehaviour
{
    public GameObject panel;
    public Button[] colorButtons = new Button[5];   // index = (int)PigmentColor
    public Image[] selectionRings = new Image[5];
    public GameObject hideWhileOpen;                 // the inventory bar: it sits where the palette opens
    MuralPuzzle puzzle;

    // The colour picked now (-1 = none yet).
    public int Selected { get; private set; } = -1;

    void Awake()
    {
        panel.SetActive(false);
        for (int i = 0; i < colorButtons.Length; i++)
        {
            int index = i;
            colorButtons[i].onClick.AddListener(() => Pick(index));
            colorButtons[i].GetComponent<Image>().color = Pigments.ToColor((PigmentColor)i);
        }
    }

    public void Open(MuralPuzzle p)
    {
        puzzle = p;
        Selected = -1;
        panel.SetActive(true);
        if (hideWhileOpen) hideWhileOpen.SetActive(false);
        for (int i = 0; i < colorButtons.Length; i++)
        {
            colorButtons[i].gameObject.SetActive(GameManager.I.HasColor((PigmentColor)i));
            selectionRings[i].enabled = false;
        }
    }

    public void Close()
    {
        panel.SetActive(false);
        if (hideWhileOpen) hideWhileOpen.SetActive(true);
    }

    public void Back() { if (puzzle && !puzzle.Completed) puzzle.Exit(); }   // "رجوع" button

    // The colours she owns, from the left of the screen to the right (what the arrow keys walk through).
    public List<int> VisibleOrder()
    {
        var list = new List<int>();
        for (int i = 0; i < colorButtons.Length; i++) if (colorButtons[i].gameObject.activeSelf) list.Add(i);
        list.Sort((a, b) => colorButtons[a].transform.position.x.CompareTo(colorButtons[b].transform.position.x));
        return list;
    }

    public void Pick(int index)
    {
        AudioManager.Click();
        Selected = index;
        puzzle.SelectColor((PigmentColor)index);
        for (int i = 0; i < selectionRings.Length; i++) selectionRings[i].enabled = i == index;
    }
}
