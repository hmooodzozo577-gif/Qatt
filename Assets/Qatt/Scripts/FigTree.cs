using UnityEngine;

// Lab 5 (Rigidbody2D): shaking the tree drops one ripe fig; the baboon leaves the trail and follows it.
public class FigTree : Interactable
{
    public Rigidbody2D fig;      // starts as Kinematic, hanging in the tree
    public Baboon baboon;
    bool dropped;

    // The tree only becomes usable once Rafeef has found out that the baboon blocks the trail.
    public override bool Available => dropped || baboon == null || baboon.Discovered;

    public override void Interact(ItemId usedItem)
    {
        if (dropped) { DialogUI.I.ShowMessage(Strings.FigNoMore); return; }
        dropped = true;
        fig.bodyType = RigidbodyType2D.Dynamic;
        fig.AddForce(new Vector2(2f, 1f), ForceMode2D.Impulse);
        baboon.GoTo(fig.transform);
        DialogUI.I.ShowMessage(Strings.FigFalls);
    }
}
