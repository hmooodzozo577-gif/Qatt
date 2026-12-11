using UnityEngine;
using UnityEngine.EventSystems;

// Keyboard interaction. Walking with the arrow keys, the player gets close to something she can use: it is
// outlined, a small bubble (icon + Enter key) bobs above it, and Enter uses it (the selected bag item is used on it).
// The mouse still works: the object under the cursor is outlined too, and the cursor becomes a hand.
public class InteractionPrompt : MonoBehaviour
{
    public enum Kind { Pickup, Talk, Give, Inspect, Use, Mix, Paint, OpenClose, Go }

    public static InteractionPrompt I { get; private set; }

    public Sprite[] normal = new Sprite[9];      // one per Kind
    public Sprite[] pressed = new Sprite[9];
    public Sprite outline;                       // 9-sliced 1 px white outline
    public float reach = 1.25f;                  // how far from its interact point the player can be

    public Interactable Hover { get; set; }      // set by ClickController from the mouse

    const float BubbleScale = 0.5f;              // half size: 3 screen pixels per art pixel at 1080p, still crisp
    SpriteRenderer bubble, frame;
    Interactable current;
    float pressedUntil;

    void Awake()
    {
        I = this;
        bubble = NewRenderer("Prompt", 120);
        frame = NewRenderer("Outline", 90);
        if (outline) { frame.sprite = outline; frame.drawMode = SpriteDrawMode.Sliced; }
        bubble.enabled = false; frame.enabled = false;
    }

    SpriteRenderer NewRenderer(string name, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Foreground";
        sr.sortingOrder = order;
        return sr;
    }

    void Update()
    {
        var gm = GameManager.I;
        var player = PlayerController.I;
        bool active = gm != null && player != null && gm.State == GameState.Exploration && !SceneLoader.IsLoading;
        if (!active) { Hide(); return; }

        // Enter must never "press" a UI button that was clicked earlier (the EventSystem would submit it).
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null) EventSystem.current.SetSelectedGameObject(null);

        Interactable best = null;
        float bestDist = reach;
        foreach (var i in Interactable.All)
        {
            if (i == null || !i.isActiveAndEnabled || !i.Available) continue;
            var col = i.GetComponent<Collider2D>();
            if (col == null || !col.enabled) continue;
            float d = Mathf.Max(0f, i.ReachDistance(player.transform.position.x));
            if (d > bestDist) continue;
            // Something that blocks the way (the baboon, the rocks) stops her short of it: not reachable yet.
            if (d > 0f && Mathf.Abs(PathBlocker.Clamp(player.transform.position.x, i.InteractX) - i.InteractX) > 0.5f) continue;
            best = i; bestDist = d;
        }
        current = best;

        var shown = Hover != null && Hover.isActiveAndEnabled ? Hover : best;
        ShowOutline(shown);
        ShowBubble(best, gm);

        bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        if (enter && DialogUI.KeyConsumedFrame != Time.frameCount && !MenuFocus.MenuJustUsed) TryInteract();
    }

    // What Enter does: use the nearest object (the selected bag item is used on it). Returns false when nothing is near.
    public bool TryInteract()
    {
        var gm = GameManager.I;
        if (current == null || gm == null || gm.State != GameState.Exploration) return false;
        pressedUntil = Time.time + 0.15f;
        var used = gm.SelectedItem;
        gm.ClearSelection();
        current.Interact(used);
        return true;
    }

    void Hide() { bubble.enabled = false; frame.enabled = false; current = null; }

    void ShowOutline(Interactable target)
    {
        frame.enabled = false;   // the white box looked bad: only the small bubble marks what can be used
        return;
#pragma warning disable CS0162
        if (!outline || target == null) { frame.enabled = false; return; }
        var b = VisibleBounds(target);
        if (b.size == Vector3.zero) { frame.enabled = false; return; }
        frame.enabled = true;
        frame.transform.position = b.center;
        frame.size = new Vector2(b.size.x + 0.3f, b.size.y + 0.3f);
        float pulse = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * 4f));
        frame.color = new Color(1f, 1f, 1f, pulse);
    }

    void ShowBubble(Interactable target, GameManager gm)
    {
        if (target == null) { bubble.enabled = false; return; }
        int k = (int)KindOf(target, gm);
        var sprite = Time.time < pressedUntil && pressed[k] ? pressed[k] : normal[k];
        if (!sprite) { bubble.enabled = false; return; }
        var b = VisibleBounds(target);
        if (b.size == Vector3.zero) b = target.GetComponent<Collider2D>().bounds;
        // The bubble's tail tip (bottom centre) sits just above the object; it bobs by one pixel at 6 frames per second.
        int[] bob = { 0, 1, 0 };
        float y = b.max.y + 0.25f + bob[(int)(Time.time * 6f) % 3] / 18f;
        bubble.enabled = true;
        bubble.sprite = sprite;
        bubble.transform.localScale = new Vector3(BubbleScale, BubbleScale, 1f);
        bubble.transform.position = new Vector3(Mathf.Round(b.center.x * 18f) / 18f, y, 0f);
    }

    // The box around what the player sees of this object (falls back to the collider).
    static Bounds VisibleBounds(Interactable target)
    {
        Bounds result = new Bounds();
        bool any = false;
        foreach (var r in target.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r.sprite == null) continue;
            if (r.name == "Shadow" || r.color.a < 0.05f) continue;
            if (!any) { result = r.bounds; any = true; } else result.Encapsulate(r.bounds);
        }
        if (!any)
        {
            var c = target.GetComponent<Collider2D>();
            if (c) { result = c.bounds; any = true; }
        }
        return any ? result : new Bounds();
    }

    static Kind KindOf(Interactable t, GameManager gm)
    {
        if (t is PickupItem || t is LitterPickup) return Kind.Pickup;
        var npc = t as NPC;
        if (npc != null) return npc.wantedItem != ItemId.None && gm.SelectedItem == npc.wantedItem ? Kind.Give : Kind.Talk;
        if (t is WaterGate) return Kind.OpenClose;
        if (t is MixingBowl) return Kind.Mix;
        if (t is MuralWall) return Kind.Paint;
        if (t is LevelExit) return Kind.Go;
        if (t is FigTree || t is RockfallPuzzle) return Kind.Use;
        return Kind.Inspect;
    }
}

