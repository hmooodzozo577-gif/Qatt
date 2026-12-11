using UnityEngine;
using UnityEngine.UI;

// Settings panel with two volume sliders: music, and effects (sound effects plus wind and water).
// The values are saved by AudioManager and stay between sessions.
public class SettingsUI : MonoBehaviour
{
    public GameObject panel;
    public Slider musicSlider, effectsSlider;
    float lastClick;

    void Awake()
    {
        musicSlider.onValueChanged.AddListener(v => AudioManager.SetMusicVolume(v));
        effectsSlider.onValueChanged.AddListener(v =>
        {
            AudioManager.SetEffectsVolume(v);
            if (Time.unscaledTime - lastClick > 0.25f) { lastClick = Time.unscaledTime; AudioManager.Click(); }   // hear the new level
        });
        // The builder saves the panel inactive; Awake runs when it is first opened, so it must not close it again.
    }

    public void Open()
    {
        panel.SetActive(true);
        musicSlider.SetValueWithoutNotify(AudioManager.MusicScale);
        effectsSlider.SetValueWithoutNotify(AudioManager.EffectsScale);
    }

    public void Close() => panel.SetActive(false);
}
