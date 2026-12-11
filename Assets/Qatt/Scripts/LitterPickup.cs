// Ethical dimension: cleaning the trail earns bonus hints (one for every 3 pieces).
public class LitterPickup : Interactable
{
    public override void Interact(ItemId usedItem)
    {
        if (PlayerController.I) PlayerController.I.PlayPickup();
        GameManager.I.AddLitter();
        AudioManager.Pickup();
        bool bonus = GameManager.I.litterCollected % 3 == 0;
        DialogUI.I.ShowMessage(bonus ? Strings.LitterBonus : Strings.LitterCollected);
        gameObject.SetActive(false);
    }
}
