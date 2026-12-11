using RTLTMPro;
using TMPro;

// Sets the text of a TextMeshPro label so RTLTMPro shapes and orders Arabic correctly.
// RTLTMPro 4.x overrides TMP_Text.text, but 3.4.x only hides it with "new", so assigning
// through a TMP_Text reference would skip the Arabic fix. Always go through this method.
public static class Txt
{
    public static void Set(TMP_Text label, string value)
    {
        if (label == null) return;
        if (label is RTLTextMeshPro rtl) rtl.text = value ?? "";
        else label.text = value ?? "";
    }
}
