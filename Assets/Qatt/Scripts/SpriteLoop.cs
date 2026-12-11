using UnityEngine;

// Plays a few sprites in a loop on a SpriteRenderer (water flowing over a channel, for example).
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteLoop : MonoBehaviour
{
    public Sprite[] frames;
    public float fps = 8f;
    SpriteRenderer sr;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }

    void Update()
    {
        if (frames == null || frames.Length == 0) return;
        sr.sprite = frames[(int)(Time.time * fps) % frames.Length];
    }
}
