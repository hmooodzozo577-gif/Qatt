public class MixingBowl : Interactable
{
    public MixingUI ui;
    public override void Interact(ItemId usedItem) => ui.Open();
}
