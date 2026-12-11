using UnityEngine;
using UnityEngine.EventSystems;

// Lab 5 (raycasting and collision): turns a left click into a world point and finds what is under it.
// Physics2D.OverlapPointAll returns every 2D collider that contains the point. (A zero-length
// Physics2D.RaycastAll is not a reliable way to ask that question, so it is not used.)
//
// Rules:
//   - Clicks on UI are ignored (the UI handles them).
//   - Only Exploration and Painting accept world clicks. Dialog, Mixing, Notebook, Cutscene and Paused ignore them.
//   - Painting: only a MuralShape can be clicked. The player never walks while painting.
//   - Exploration: an enabled Interactable wins over the ground. If several overlap, the one with the
//     smallest collider wins (the litter lying on the ochre patch, not the patch).
//   - The ground (tag "Walkable") is walked to only when no Interactable was hit.
//   - If the state changed while the player was walking (a dialog or menu opened), the interaction is skipped.
public class ClickController : MonoBehaviour
{
    public Camera cam;

    void Awake()
    {
        if (!cam) cam = GetComponent<Camera>();
        Physics2D.queriesHitTriggers = true;   // every interactable uses a trigger collider
    }

    public Texture2D pointerCursor, handCursor;     // delivered cursors (optional)
    public Vector2 pointerHotspot = new Vector2(2, 2), handHotspot = new Vector2(7, 1);
    bool handShown;

    // What is under the mouse: it is outlined and the cursor becomes a hand.
    void UpdateHover()
    {
        var gm = GameManager.I;
        Interactable over = null;
        if (gm != null && cam != null && gm.State == GameState.Exploration &&
            !(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            over = FindInteractable(Physics2D.OverlapPointAll(cam.ScreenToWorldPoint(Input.mousePosition)));
        if (InteractionPrompt.I) InteractionPrompt.I.Hover = over;
        bool hand = over != null;
        if (pointerCursor && handCursor && (hand != handShown || Time.frameCount < 3))
        {
            handShown = hand;
            Cursor.SetCursor(hand ? handCursor : pointerCursor, hand ? handHotspot : pointerHotspot, CursorMode.Auto);
        }
    }

    void Update()
    {
        UpdateHover();
        if (!Input.GetMouseButtonDown(0)) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        var gm = GameManager.I;
        if (gm == null || cam == null) return;
        if (gm.State != GameState.Exploration && gm.State != GameState.Painting) return;

        Vector2 world = cam.ScreenToWorldPoint(Input.mousePosition);
        Collider2D[] hits = Physics2D.OverlapPointAll(world);

        if (gm.State == GameState.Painting)
        {
            MuralShape shape = FindShape(hits);
            if (shape != null && shape.Puzzle != null) shape.Puzzle.TryPaint(shape);
            return;
        }

        var player = PlayerController.I;
        if (player == null) return;

        Interactable target = FindInteractable(hits);
        if (target != null)
        {
            ItemId used = gm.SelectedItem;
            player.MoveTo(target.InteractX, () =>
            {
                if (gm.State != GameState.Exploration) return;      // a dialog or menu opened meanwhile
                if (target == null || !target.isActiveAndEnabled) return;   // picked up or disabled meanwhile
                gm.ClearSelection();
                target.Interact(used);
            });
            return;
        }

        // Walking is on the arrow keys now (PlayerController); a click on the ground does nothing.
    }

    static MuralShape FindShape(Collider2D[] hits)
    {
        foreach (var h in hits)
        {
            var s = h.GetComponent<MuralShape>();
            if (s != null && s.isActiveAndEnabled) return s;
        }
        return null;
    }

    static Interactable FindInteractable(Collider2D[] hits)
    {
        Interactable best = null;
        float bestArea = float.MaxValue;
        foreach (var h in hits)
        {
            var i = h.GetComponent<Interactable>();
            if (i == null || !i.isActiveAndEnabled || !i.Available) continue;
            Vector3 size = h.bounds.size;
            float area = size.x * size.y;
            if (area < bestArea) { best = i; bestArea = area; }
        }
        return best;
    }

    static bool HitsWalkable(Collider2D[] hits)
    {
        foreach (var h in hits)
            if (h.CompareTag("Walkable")) return true;
        return false;
    }
}
