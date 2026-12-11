using UnityEngine;

// Lab 5 (Rigidbody2D + collision): use the branch on the rocks to clear the path.
// The interactPoint must stand in front of the PathBlocker, otherwise the player can never reach the rocks.
public class RockfallPuzzle : Interactable
{
    public ItemId requiredItem = ItemId.Branch;
    public Rigidbody2D[] rocks;          // start as Kinematic
    public PathBlocker blocker;
    public Vector2 push = new Vector2(4f, 3f);
    bool done;

    public override void Interact(ItemId usedItem)
    {
        if (done) return;
        if (usedItem != requiredItem)
        {
            DialogUI.I.ShowMessage(Strings.RocksNeedTool);
            return;
        }
        done = true;
        if (PlayerController.I) PlayerController.I.PlayBranch();
        AudioManager.Rockfall();
        GameManager.I.RemoveItem(requiredItem);
        foreach (var r in rocks)
        {
            if (!r) continue;
            r.bodyType = RigidbodyType2D.Dynamic;
            r.AddForce(push * Random.Range(0.8f, 1.2f), ForceMode2D.Impulse);
            r.AddTorque(-3f, ForceMode2D.Impulse);
            Destroy(r.gameObject, 3f);
        }
        if (blocker) blocker.enabled = false;
        GetComponent<Collider2D>().enabled = false;
        DialogUI.I.ShowMessage(Strings.RocksCleared);
    }
}
