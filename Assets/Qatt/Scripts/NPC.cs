using UnityEngine;
using UnityEngine.Events;

public class NPC : Interactable
{
    [TextArea] public string[] introLines;
    [TextArea] public string[] repeatLines;
    public ItemId wantedItem = ItemId.None;   // item the NPC wants (None = gives the reward on the first talk)
    public ItemId rewardItem = ItemId.None;
    [TextArea] public string[] thanksLines;
    public UnityEvent onRewardGiven = new UnityEvent();

    bool talked, rewarded;

    public override void Interact(ItemId usedItem)
    {
        if (!rewarded && rewardItem != ItemId.None)
        {
            bool freeGift = wantedItem == ItemId.None;
            bool trade = wantedItem != ItemId.None && usedItem == wantedItem;
            if (freeGift || trade)
            {
                rewarded = true;
                if (trade) { GameManager.I.RemoveItem(wantedItem); if (PlayerController.I) PlayerController.I.PlayHandOver(); }
                GameManager.I.AddItem(rewardItem);
                AudioManager.Pickup();
                var lines = freeGift && !talked ? Combine(introLines, thanksLines) : thanksLines;
                talked = true;
                DialogUI.I.Show(displayName, lines, () => onRewardGiven.Invoke());
                return;
            }
        }
        DialogUI.I.Show(displayName, talked && repeatLines != null && repeatLines.Length > 0 ? repeatLines : introLines);
        talked = true;
    }

    static string[] Combine(string[] a, string[] b)
    {
        a = a ?? new string[0]; b = b ?? new string[0];
        var r = new string[a.Length + b.Length];
        a.CopyTo(r, 0); b.CopyTo(r, a.Length);
        return r;
    }
}
