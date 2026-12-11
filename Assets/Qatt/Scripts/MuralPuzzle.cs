using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEvent = UnityEngine.Events.UnityEvent;

// The mural. Mouse: pick a colour in the palette, click a region. Keyboard: Left/Right choose the colour, Up goes to
// the mural, the arrows move over the regions, Enter paints, Down from the bottom row goes back to the palette,
// Esc goes back to walking.
public class MuralPuzzle : MonoBehaviour
{
    public MuralShape[] shapes;
    public Transform focusPoint;
    public float focusSize = 2.6f;
    public PaletteUI palette;
    public UnityEvent onCompleted = new UnityEvent();
    public Sprite cursorSprite;                     // 9-sliced box around the region the keyboard is on

    public bool Completed { get; private set; }
    PigmentColor selected;
    bool hasSelected;

    readonly List<List<MuralShape>> rows = new List<List<MuralShape>>();
    int curRow, curCol, enteredFrame = -1;
    bool inPalette = true;
    SpriteRenderer cursor;

    void Awake()
    {
        foreach (var s in shapes)
        {
            s.Puzzle = this;
            s.Renderer.color = Pigments.Faded;
        }
        BuildRows();
    }

    // Regions grouped by their row (same y), each row from left to right.
    void BuildRows()
    {
        rows.Clear();
        var sorted = new List<MuralShape>(shapes);
        sorted.Sort((a, b) => b.transform.localPosition.y.CompareTo(a.transform.localPosition.y));
        foreach (var s in sorted)
        {
            if (rows.Count == 0 || Mathf.Abs(rows[rows.Count - 1][0].transform.localPosition.y - s.transform.localPosition.y) > 0.4f)
                rows.Add(new List<MuralShape>());
            rows[rows.Count - 1].Add(s);
        }
        foreach (var r in rows) r.Sort((a, b) => a.transform.localPosition.x.CompareTo(b.transform.localPosition.x));
    }

    public bool AllColorsReady()
    {
        foreach (var s in shapes)
            if (!GameManager.I.HasColor(s.target)) return false;
        return true;
    }

    public void Enter()
    {
        hasSelected = false;
        inPalette = true;
        curRow = Mathf.Max(0, rows.Count - 1); curCol = 0;
        enteredFrame = Time.frameCount;
        ShowPlayer(false);          // she may be standing in front of the mural: do not cover the shapes
        CameraFollow.I.Focus(focusPoint.position, focusSize);
        palette.Open(this);
        GameManager.I.SetState(GameState.Painting);
    }

    public void Exit()
    {
        CameraFollow.I.Release();
        palette.Close();
        if (cursor) cursor.enabled = false;
        ShowPlayer(true);
        GameManager.I.SetState(GameState.Exploration);
    }

    static readonly List<SpriteRenderer> hidden = new List<SpriteRenderer>();

    static void ShowPlayer(bool visible)
    {
        if (!visible)
        {
            hidden.Clear();
            if (PlayerController.I == null) return;
            foreach (var r in PlayerController.I.GetComponentsInChildren<SpriteRenderer>(false))
                if (r.enabled) { r.enabled = false; hidden.Add(r); }
        }
        else
        {
            foreach (var r in hidden) if (r) r.enabled = true;
            hidden.Clear();
        }
    }

    // ---- keyboard ----

    void Update()
    {
        var gm = GameManager.I;
        bool on = gm != null && gm.State == GameState.Painting && !Completed;
        if (!on) { if (cursor) cursor.enabled = false; return; }
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null) EventSystem.current.SetSelectedGameObject(null);
        if (Time.frameCount == enteredFrame) return;      // the Enter that opened the mural must not paint

        bool left = Pressed(KeyCode.LeftArrow, KeyCode.A), right = Pressed(KeyCode.RightArrow, KeyCode.D);
        bool up = Pressed(KeyCode.UpArrow, KeyCode.W), down = Pressed(KeyCode.DownArrow, KeyCode.S);
        bool enter = (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) && DialogUI.KeyConsumedFrame != Time.frameCount;
        Handle(left, right, up, down, enter);
    }

    // One step of keyboard control (also what the scripted play test calls).
    public void Handle(bool left, bool right, bool up, bool down, bool enter)
    {
        if (inPalette)
        {
            var order = palette.VisibleOrder();
            if (order.Count == 0) return;
            int at = order.IndexOf(palette.Selected);
            if (left || right)
            {
                int next = at < 0 ? 0 : Mathf.Clamp(at + (right ? 1 : -1), 0, order.Count - 1);
                if (next != at || palette.Selected < 0) palette.Pick(order[next]);
            }
            else if (up) GoToMural();
            else if (enter && palette.Selected < 0) palette.Pick(order[0]);
        }
        else if (rows.Count > 0)
        {
            if (left) curCol = Mathf.Max(0, curCol - 1);
            else if (right) curCol = Mathf.Min(rows[curRow].Count - 1, curCol + 1);
            else if (up && curRow > 0) MoveRow(curRow - 1);
            else if (down)
            {
                if (curRow < rows.Count - 1) MoveRow(curRow + 1);
                else inPalette = true;
            }
            else if (enter) TryPaint(rows[curRow][curCol]);
        }
        ShowCursor();
    }

    static bool Pressed(KeyCode a, KeyCode b) => Input.GetKeyDown(a) || Input.GetKeyDown(b);

    // Going up into the mural: start on the first unpainted region that needs the chosen colour.
    void GoToMural()
    {
        inPalette = false;      // the cursor stays where it was (the bottom row the first time)
        curRow = Mathf.Clamp(curRow, 0, rows.Count - 1);
        curCol = Mathf.Clamp(curCol, 0, rows[curRow].Count - 1);
    }

    bool SelectNext(PigmentColor c)
    {
        for (int r = 0; r < rows.Count; r++)
            for (int i = 0; i < rows[r].Count; i++)
                if (!rows[r][i].Done && rows[r][i].target == c) { curRow = r; curCol = i; return true; }
        return false;
    }

    void MoveRow(int row)
    {
        float x = rows[curRow][curCol].transform.localPosition.x;
        int best = 0; float bd = float.MaxValue;
        for (int i = 0; i < rows[row].Count; i++)
        {
            float d = Mathf.Abs(rows[row][i].transform.localPosition.x - x);
            if (d < bd) { bd = d; best = i; }
        }
        curRow = row; curCol = best;
    }

    void ShowCursor()
    {
        if (cursor == null)
        {
            var go = new GameObject("KeyboardCursor");
            go.transform.SetParent(transform, false);
            cursor = go.AddComponent<SpriteRenderer>();
            cursor.sortingLayerName = "Foreground";
            cursor.sortingOrder = 130;
            if (cursorSprite) { cursor.sprite = cursorSprite; cursor.drawMode = SpriteDrawMode.Sliced; }
        }
        if (inPalette || !cursorSprite || rows.Count == 0) { cursor.enabled = false; return; }
        var b = rows[curRow][curCol].Renderer.bounds;
        cursor.enabled = true;
        cursor.transform.position = b.center;
        cursor.size = new Vector2(b.size.x + 0.22f, b.size.y + 0.22f);
        cursor.color = new Color(1f, 0.85f, 0.35f, 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.time * 5f)));
    }

    // Hint (option C): choosing a color makes every unpainted shape that needs it pulse for a moment.
    public void SelectColor(PigmentColor c)
    {
        selected = c; hasSelected = true;
        if (pulseRoutine != null) StopCoroutine(pulseRoutine);
        pulseRoutine = StartCoroutine(Pulse(c));
    }

    Coroutine pulseRoutine;
    readonly Dictionary<MuralShape, Vector3> baseScale = new Dictionary<MuralShape, Vector3>();

    IEnumerator Pulse(PigmentColor c)
    {
        foreach (var s in shapes) if (!baseScale.ContainsKey(s)) baseScale[s] = s.transform.localScale;
        const float duration = 2.5f;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = 1f + 0.18f * Mathf.Abs(Mathf.Sin(t * 5f)) * (1f - t / duration);
            foreach (var s in shapes)
                s.transform.localScale = (!s.Done && s.target == c) ? baseScale[s] * k : baseScale[s];
            yield return null;
        }
        foreach (var s in shapes) s.transform.localScale = baseScale[s];
        pulseRoutine = null;
    }

    public void TryPaint(MuralShape s)
    {
        if (Completed || s.Done) return;
        if (!hasSelected) { DialogUI.I.ShowMessage(Strings.PickColorFirst); return; }
        if (selected != s.target)
        {
            AudioManager.Wrong();
            StartCoroutine(Shake(s.transform));
            return;
        }
        s.Done = true;
        s.Renderer.color = Pigments.ToColor(selected);
        AudioManager.Brush();
        AudioManager.Chime();
        foreach (var other in shapes) if (!other.Done) return;
        Completed = true;
        AudioManager.MuralRestored();
        StartCoroutine(FinishSoon());
    }

    IEnumerator FinishSoon()
    {
        if (cursor) cursor.enabled = false;
        yield return new WaitForSeconds(0.8f);
        Exit();
        onCompleted.Invoke();
    }

    IEnumerator Shake(Transform t)
    {
        Vector3 start = t.localPosition;
        for (float e = 0; e < 0.3f; e += Time.deltaTime)
        {
            t.localPosition = start + new Vector3(Mathf.Sin(e * 60f) * 0.05f, 0f, 0f);
            yield return null;
        }
        t.localPosition = start;
    }
}

