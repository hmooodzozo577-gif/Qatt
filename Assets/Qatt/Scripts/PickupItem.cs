using UnityEngine;

public class PickupItem : Interactable
{
    public ItemId item;
    [TextArea] public string message = Strings.PickedUp;

    public override void Interact(ItemId usedItem)
    {
        if (PlayerController.I) PlayerController.I.PlayPickup();
        GameManager.I.AddItem(item);
        AudioManager.Pickup();
        DialogUI.I.ShowMessage(message);
        gameObject.SetActive(false);
    }
}
