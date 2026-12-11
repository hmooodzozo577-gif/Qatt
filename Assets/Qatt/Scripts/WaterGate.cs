using UnityEngine;

public class WaterGate : Interactable
{
    public bool open;
    public Transform handle;           // rotated 90 degrees when open
    public WaterChannelPuzzle puzzle;

    void Start() => Refresh();

    public override void Interact(ItemId usedItem)
    {
        if (puzzle == null || puzzle.Solved) return;
        open = !open;
        AudioManager.Water();
        Refresh();
        puzzle.Check();
    }

    void Refresh()
    {
        if (handle) handle.localRotation = Quaternion.Euler(0f, 0f, open ? 90f : 0f);
    }
}
