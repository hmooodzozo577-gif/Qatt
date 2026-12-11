using UnityEngine;

// A signpost (or, in the majlis, a door) at the end of a level: the player decides when to leave.
// It only works after the mural is restored, and from then on it glows so it is easy to find.
public class LevelExit : Interactable
{
    public SpriteRenderer art;      // the final art renderer (optional)
    public Sprite[] glowFrames;     // none, soft, full, soft (optional)
    Transform arrow;

    void Awake() { arrow = transform.Find("Arrow"); }

    void Update()
    {
        var lm = LevelManager.I;
        if (lm == null || !lm.Completed) return;
        if (art && glowFrames != null && glowFrames.Length > 0)
            art.sprite = glowFrames[(int)(Time.time * 6f) % glowFrames.Length];
        else if (arrow != null)
        {
            float k = 1f + 0.15f * Mathf.Sin(Time.time * 4f);
            arrow.localScale = new Vector3(k, k, 1f) * 0.7f;
        }
    }

    public override void Interact(ItemId usedItem)
    {
        var lm = LevelManager.I;
        if (lm == null) return;
        if (!lm.Completed) { DialogUI.I.ShowMessage(Strings.ExitSignDone); return; }
        DialogUI.I.Show(Strings.Rafeef, new[] { lm.nextScene == "MainMenu" ? Strings.ExitDoor : Strings.ExitSign }, lm.GoNext);
    }
}
