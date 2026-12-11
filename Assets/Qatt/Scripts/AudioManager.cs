using System.Collections;
using UnityEngine;

// Lives on the Bootstrap prefab, which survives scene loads (GameManager calls DontDestroyOnLoad on it),
// so music and ambience carry across scenes; the Bootstrap copy in the next scene destroys itself.
// Three sources: music (looping, crossfaded), ambience (looping, per level) and sfx (one-shots).
// Every clip is optional: a missing clip is silent, and the newer events fall back to "chime".
// Clips are assigned by QattSceneBuilder from Assets/Qatt/Audio (see Asset_Handoff.md).
public class AudioManager : MonoBehaviour
{
    public static AudioManager I { get; private set; }

    public AudioSource music;
    public AudioSource ambience;
    public AudioSource sfx;
    public AudioClip pickup, chime, wrong, click;
    public AudioClip colorMade, muralRestored, levelComplete, footstep;   // optional; the first three fall back to chime
    public AudioClip jump, baboon, water, brush, rockfall;                 // optional; silent when missing
    public AudioClip menuMusic;
    public float musicFade = 1f;   // seconds; unscaled, so it also runs while the game is paused

    float musicVolume = 1f, ambienceVolume = 1f;   // the levels set in the scene (the player's sliders scale them)
    Coroutine musicFadeRoutine;

    // Player settings, 0..1, saved between sessions. Music is the music track; "effects" are the sound effects
    // and the ambience (wind, water).
    public static float MusicScale { get; private set; } = 1f;
    public static float EffectsScale { get; private set; } = 1f;
    const string KeyMusic = "MusicVolume", KeyEffects = "EffectsVolume";

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
        if (music) musicVolume = music.volume;
        if (ambience) ambienceVolume = ambience.volume;
        MusicScale = PlayerPrefs.GetFloat(KeyMusic, 1f);
        EffectsScale = PlayerPrefs.GetFloat(KeyEffects, 1f);
        ApplyVolumes();
    }

    public static void SetMusicVolume(float v)
    {
        MusicScale = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(KeyMusic, MusicScale);
        if (I) I.ApplyVolumes();
    }

    public static void SetEffectsVolume(float v)
    {
        EffectsScale = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(KeyEffects, EffectsScale);
        if (I) I.ApplyVolumes();
    }

    void ApplyVolumes()
    {
        if (music && musicFadeRoutine == null) music.volume = musicVolume * MusicScale;
        if (ambience) ambience.volume = ambienceVolume * EffectsScale;
    }

    public static void Pickup() { if (I) I.Play(I.pickup); }
    public static void Chime() { if (I) I.Play(I.chime); }
    public static void Wrong() { if (I) I.Play(I.wrong); }
    public static void Click() { if (I) I.Play(I.click); }
    public static void ColorMade() { if (I) I.Play(I.colorMade ? I.colorMade : I.chime); }
    public static void MuralRestored() { if (I) I.Play(I.muralRestored ? I.muralRestored : I.chime); }
    public static void LevelComplete() { if (I) I.Play(I.levelComplete ? I.levelComplete : I.chime); }
    public static void Footstep() { if (I) I.Play(I.footstep); }
    public static void Jump() { if (I) I.Play(I.jump); }
    public static void Baboon() { if (I) I.Play(I.baboon); }
    public static void Water() { if (I) I.Play(I.water ? I.water : I.click); }
    public static void Brush() { if (I) I.Play(I.brush); }
    public static void Rockfall() { if (I) I.Play(I.rockfall); }

    public static void PlayMenuMusic() { if (I) PlayMusic(I.menuMusic); }

    // Same clip: keeps playing (no restart on scene change). Null: keeps whatever is playing.
    // Another clip: fades the current one out, then starts the new one.
    public static void PlayMusic(AudioClip clip)
    {
        if (!I || !I.music || !clip || I.music.clip == clip) return;
        if (I.musicFadeRoutine != null) I.StopCoroutine(I.musicFadeRoutine);
        I.musicFadeRoutine = I.StartCoroutine(I.SwitchMusic(clip));
    }

    // Null stops the ambience (for example in the main menu or a level without ambience).
    public static void PlayAmbience(AudioClip clip)
    {
        if (!I || !I.ambience || I.ambience.clip == clip) return;
        I.ambience.Stop();
        I.ambience.clip = clip;
        if (!clip) return;
        I.ambience.loop = true;
        I.ambience.Play();
    }

    IEnumerator SwitchMusic(AudioClip clip)
    {
        if (music.isPlaying && musicFade > 0f)
            for (float t = 0f; t < musicFade; t += Time.unscaledDeltaTime)
            {
                music.volume = musicVolume * MusicScale * (1f - t / musicFade);
                yield return null;
            }
        music.clip = clip;
        music.loop = true;
        music.volume = musicVolume * MusicScale;
        music.Play();
        musicFadeRoutine = null;
    }

    void Play(AudioClip c) { if (c && sfx) sfx.PlayOneShot(c, EffectsScale); }
}
