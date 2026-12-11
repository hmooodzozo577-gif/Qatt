using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ColorBarUI : MonoBehaviour
{
    public Image[] slots = new Image[5];   // index = (int)PigmentColor
    public TMP_Text countText;

    void Start() { GameManager.I.Changed += Refresh; Refresh(); }
    void OnDestroy() { if (GameManager.I != null) GameManager.I.Changed -= Refresh; }

    void Refresh()
    {
        int n = 0;
        for (int i = 0; i < slots.Length; i++)
        {
            bool has = GameManager.I.HasColor((PigmentColor)i);
            if (has) n++;
            slots[i].color = has ? Pigments.ToColor((PigmentColor)i) : new Color(1f, 1f, 1f, 0.25f);
        }
        Txt.Set(countText, Strings.ColorCount(n));
    }
}
