using UnityEngine;

public class InventoryUI : MonoBehaviour
{
    public Transform slotParent;        // HorizontalLayoutGroup with Reverse Arrangement on (first item on the right)
    public InventorySlot slotPrefab;

    void Start() { GameManager.I.Changed += Refresh; Refresh(); }
    void OnDestroy() { if (GameManager.I != null) GameManager.I.Changed -= Refresh; }

    void Refresh()
    {
        var gm = GameManager.I;
        foreach (Transform c in slotParent) Destroy(c.gameObject);
        foreach (var id in gm.inventory)
            Instantiate(slotPrefab, slotParent).Setup(gm.GetData(id), id, gm.SelectedItem == id);
    }
}
