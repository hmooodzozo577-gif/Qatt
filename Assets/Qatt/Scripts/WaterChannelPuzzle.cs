using UnityEngine;

public class WaterChannelPuzzle : MonoBehaviour
{
    public WaterGate[] gates;
    public bool[] solution;
    public GameObject[] enableOnSolved;    // start inactive
    public GameObject[] disableOnSolved;
    [TextArea] public string solvedMessage = Strings.GardenWatered;
    public SpriteRenderer soil;            // optional: the garden soil, which turns dark and wet when the water arrives
    public Sprite wetSoil;
    public bool Solved { get; private set; }

    public void Check()
    {
        if (Solved || gates == null || solution == null || gates.Length != solution.Length) return;
        for (int i = 0; i < gates.Length; i++)
            if (gates[i].open != solution[i]) return;
        Solved = true;
        foreach (var g in enableOnSolved) if (g) g.SetActive(true);
        foreach (var g in disableOnSolved) if (g) g.SetActive(false);
        if (soil && wetSoil) soil.sprite = wetSoil;
        AudioManager.Chime();
        DialogUI.I.ShowMessage(solvedMessage);
    }
}
