using UnityEngine;

public class MuralWall : Interactable
{
    public MuralPuzzle puzzle;

    // The mural is wide: anywhere in front of it counts, not only the spot to its left.
    public override float ReachDistance(float px)
    {
        var c = GetComponent<Collider2D>();
        if (c == null) return base.ReachDistance(px);
        var b = c.bounds;
        return Mathf.Max(0f, Mathf.Abs(px - b.center.x) - b.extents.x - 0.2f);
    }

    public override void Interact(ItemId usedItem)
    {
        if (puzzle.Completed) { DialogUI.I.ShowMessage(Strings.MuralDone); return; }
        if (!puzzle.AllColorsReady())
        {
            DialogUI.I.Show(Strings.Rafeef, Strings.MuralMissingColors);
            return;
        }
        puzzle.Enter();
    }
}
