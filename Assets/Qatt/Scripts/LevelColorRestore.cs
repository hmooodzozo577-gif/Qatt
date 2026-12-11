using System.Collections;
using UnityEngine;

// The level's scenery starts washed out. When the mural is restored, the vivid copies of the background layers are
// revealed by a soft wipe that crosses the screen from right to left (shader Qatt/SpriteWipe), so the colour visibly
// spreads while the camera pans.
public class LevelColorRestore : MonoBehaviour
{
    public SpriteRenderer[] vivid;
    public Material wipeMaterial;       // Qatt/SpriteWipe; without it the layers just fade in
    public float seconds = 5f;
    const float Soft = 0.3f;

    static readonly int EdgeId = Shader.PropertyToID("_QattWipeEdge");

    void Awake()
    {
        Shader.SetGlobalFloat(EdgeId, 10f);                  // nothing vivid yet
        foreach (var r in vivid)
            if (r && wipeMaterial) { r.sharedMaterial = wipeMaterial; r.color = Color.white; }
    }

    public void Restore() => StartCoroutine(Fade());

    IEnumerator Fade()
    {
        if (!wipeMaterial) { yield return FadeAlpha(); yield break; }
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / seconds);
            Shader.SetGlobalFloat(EdgeId, Mathf.Lerp(1f, -Soft, k));   // front goes from the right edge to past the left edge
            yield return null;
        }
        Shader.SetGlobalFloat(EdgeId, -Soft);
    }

    IEnumerator FadeAlpha()
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            SetAlpha(t / seconds);
            yield return null;
        }
        SetAlpha(1f);
    }

    void SetAlpha(float a)
    {
        foreach (var r in vivid) if (r) r.color = new Color(1f, 1f, 1f, a);
    }
}
