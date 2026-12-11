using System;
using TMPro;
using UnityEngine;

// Dialog lines and one-line messages. The panel is a full-screen transparent Button that calls Next(),
// so a click anywhere (or Enter / Space) continues the dialog and never reaches the world behind it.
// The box is sized to its text: as wide as the longest line needs (up to maxBodyWidth), as tall as the wrapped text.
public class DialogUI : MonoBehaviour
{
    public static DialogUI I { get; private set; }

    public GameObject panel;
    public RectTransform box;
    public TMP_Text speakerText;
    public TMP_Text bodyText;
    public TMP_Text hintText;
    public float maxBodyWidth = 1000f, minBodyWidth = 260f;

    string[] lines;
    int index;
    Action onDone;
    GameState previous;
    int shownFrame = -1;

    void Awake()
    {
        I = this;
        panel.SetActive(false);
    }

    void Update()
    {
        // Enter and Space also continue; the frame the dialog opened is skipped so the same key press that
        // started it (an interaction on Enter) does not close it again.
        if (!panel.activeSelf || Time.frameCount <= shownFrame + 1) return;
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
        {
            KeyConsumedFrame = Time.frameCount;   // the same key press must not also interact or jump
            Next();
        }
    }

    public static int KeyConsumedFrame = -1;

    public void ShowMessage(string message) => Show("", new[] { message });

    public void Show(string speaker, string[] newLines, Action done = null)
    {
        if (newLines == null || newLines.Length == 0) { done?.Invoke(); return; }
        if (!panel.activeSelf) previous = GameManager.I.State;
        lines = newLines;
        index = 0;
        onDone = done;
        Txt.Set(speakerText, speaker);
        speakerText.gameObject.SetActive(!string.IsNullOrEmpty(speaker));
        Txt.Set(bodyText, lines[0]);
        panel.SetActive(true);
        shownFrame = Time.frameCount;
        Fit();
        GameManager.I.SetState(GameState.Dialog);
    }

    public void Next()
    {
        if (!panel.activeSelf) return;
        index++;
        if (index < lines.Length) { Txt.Set(bodyText, lines[index]); Fit(); return; }
        panel.SetActive(false);
        GameManager.I.SetState(previous);
        var cb = onDone; onDone = null;
        cb?.Invoke();
    }

    // Sizes the box to the current line.
    void Fit()
    {
        if (!box) return;
        bodyText.enableAutoSizing = false;
        Vector2 pref = bodyText.GetPreferredValues(bodyText.text, maxBodyWidth, 0f);
        bool hasSpeaker = speakerText.gameObject.activeSelf;
        float speakerW = hasSpeaker ? speakerText.GetPreferredValues(speakerText.text, 600f, 0f).x : 0f;
        float hintW = hintText ? Mathf.Min(hintText.GetPreferredValues(hintText.text, 600f, 0f).x, 330f) : 0f;
        float innerW = Mathf.Clamp(Mathf.Max(pref.x, speakerW), minBodyWidth, maxBodyWidth);
        float bodyH = Mathf.Max(pref.y, 36f);
        float headerH = hasSpeaker ? 48f : 0f;
        float boxW = innerW + 64f;
        float boxH = 24f + headerH + bodyH + 54f;   // top padding, speaker, text, hint row
        box.sizeDelta = new Vector2(Mathf.Max(boxW, hintW + 90f), boxH);
        var bodyRt = (RectTransform)bodyText.transform;
        bodyRt.anchoredPosition = new Vector2(-30f, -(18f + headerH));
        bodyRt.sizeDelta = new Vector2(innerW, bodyH);
    }
}
