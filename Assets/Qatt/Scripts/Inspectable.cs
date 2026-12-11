using UnityEngine;

public class Inspectable : Interactable
{
    public string speaker = Strings.Rafeef;
    [TextArea] public string[] lines;

    public override void Interact(ItemId usedItem) => DialogUI.I.Show(speaker, lines);
}
