using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventorySlot : MonoBehaviour
{
    public Image icon;
    public Image frame;
    public TMP_Text label;
    public Button button;
    public Sprite normalFrame, selectedFrame;   // optional frame art; without it the frame is tinted


    public void Setup(ItemData data, ItemId id, bool selected)
    {
        if (data != null)
        {
            icon.sprite = data.icon;
            icon.color = data.tint;
        }
        Txt.Set(label, GameManager.I.NameOf(id));
        if (normalFrame && selectedFrame)
        {
            frame.sprite = selected ? selectedFrame : normalFrame;
            frame.color = Color.white;
        }
        else frame.color = selected ? (Color)new Color32(0xE9, 0xC4, 0x6A, 0xFF) : new Color32(0x4A, 0x34, 0x26, 0xFF);
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => { AudioManager.Click(); GameManager.I.Select(id); });
    }
}
