using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Keyboard use of every menu: while a menu panel is open its buttons and sliders get a gold focus frame; the arrows
// move between them (the EventSystem does that), Enter presses, Left/Right change a slider, Esc goes back.
// Lives on a canvas. On the main menu the canvas' own buttons are the menu; in a level only the panels listed
// in Modals are (the always-visible bars are not touched, the arrows walk there).
public class MenuFocus : MonoBehaviour
{
    public Sprite frameSprite;
    public bool canvasButtonsAreMenu;               // main menu

    static readonly string[] Modals = { "PausePanel", "LevelCompletePanel", "MixingPanel", "NotebookPanel", "AboutPanel", "SettingsPanel" };
    static MenuFocus active;
    int lastIndex;

    // The last frame in which a menu was open. An Enter that closes a menu must not also use the object behind it.
    public static int LastOpenFrame = -10;
    public static bool MenuJustUsed => Time.frameCount - LastOpenFrame <= 1;

    Canvas canvas;
    Image frame;
    Transform scope;
    int scopeSince;

    void Awake() { canvas = GetComponent<Canvas>(); active = this; }

    // The topmost open panel, or null.
    Transform OpenModal()
    {
        Transform top = null; int topIndex = -1;
        foreach (var n in Modals)
        {
            var t = transform.Find(n);
            if (t != null && t.gameObject.activeInHierarchy && t.GetSiblingIndex() > topIndex) { top = t; topIndex = t.GetSiblingIndex(); }
        }
        return top;
    }

    List<Selectable> Items(Transform modal)
    {
        var list = new List<Selectable>();
        if (modal != null) list.AddRange(modal.GetComponentsInChildren<Selectable>(false));
        else if (canvasButtonsAreMenu) foreach (Transform c in transform) { var s = c.GetComponent<Selectable>(); if (s && c.gameObject.activeInHierarchy) list.Add(s); }
        list.RemoveAll(s => !s.IsInteractable() || !s.gameObject.activeInHierarchy || s.GetComponent<MenuFocusIgnore>() != null);
        // Reading order, right first (the UI is right-to-left).
        list.Sort((a, b) =>
        {
            float dy = b.transform.position.y - a.transform.position.y;
            if (Mathf.Abs(dy) > 8f) return dy > 0 ? 1 : -1;
            return b.transform.position.x.CompareTo(a.transform.position.x);
        });
        return list;
    }

    void Update()
    {
        var es = EventSystem.current;
        if (es == null) return;
        var modal = OpenModal();
        bool menuOpen = modal != null || canvasButtonsAreMenu;
        if (!menuOpen) { scope = null; if (frame) frame.enabled = false; return; }
        LastOpenFrame = Time.frameCount;

        if (modal != scope) { scope = modal; scopeSince = Time.frameCount; lastIndex = 0; es.SetSelectedGameObject(null); }
        if (Time.frameCount - scopeSince < 2) { if (frame) frame.enabled = false; return; }   // the Enter that opened it is over

        var items = Items(modal);
        if (items.Count == 0) return;
        var cur = es.currentSelectedGameObject ? es.currentSelectedGameObject.GetComponent<Selectable>() : null;
        if (cur != null && items.Contains(cur)) lastIndex = items.IndexOf(cur);
        else es.SetSelectedGameObject(items[Mathf.Clamp(lastIndex, 0, items.Count - 1)].gameObject);   // buttons that were rebuilt keep their place
    }

    void LateUpdate()
    {
        var es = EventSystem.current;
        bool show = es != null && es.currentSelectedGameObject != null && (scope != null || canvasButtonsAreMenu)
                    && Time.frameCount - scopeSince >= 2 && canvas != null;
        if (!show) { if (frame) frame.enabled = false; return; }
        if (frame == null)
        {
            var go = new GameObject("FocusFrame", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            frame = go.AddComponent<Image>();
            frame.raycastTarget = false;
            if (frameSprite) { frame.sprite = frameSprite; frame.type = Image.Type.Sliced; }
        }
        var rt = es.currentSelectedGameObject.GetComponent<RectTransform>();
        if (rt == null) { frame.enabled = false; return; }
        frame.enabled = true;
        frame.transform.SetAsLastSibling();
        var corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        var f = (RectTransform)frame.transform;
        f.position = (corners[0] + corners[2]) / 2f;
        float k = 1f / canvas.scaleFactor;
        f.sizeDelta = new Vector2((corners[2].x - corners[0].x) * k + 18f, (corners[2].y - corners[0].y) * k + 18f);
        frame.color = new Color(1f, 0.85f, 0.3f, 0.7f + 0.3f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)));
    }

    // Esc: close the innermost thing that has a way back. Returns false when nothing did (then Esc pauses).
    public static bool TryBack()
    {
        if (active == null) return false;
        var m = active.OpenModal();
        if (m == null) return false;
        if (m.name == "PausePanel" || m.name == "LevelCompletePanel") return false;
        var close = m.Find("Box/Close") ?? m.Find("Close");
        var btn = close ? close.GetComponent<Button>() : null;
        if (btn == null) return false;
        btn.onClick.Invoke();
        return true;
    }
}

// Put on a button the keyboard focus should skip.
public class MenuFocusIgnore : MonoBehaviour { }


