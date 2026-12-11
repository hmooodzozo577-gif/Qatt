using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Playables;

public class LevelManager : MonoBehaviour
{
    public static LevelManager I { get; private set; }

    public int levelNumber = 1;
    public string levelTitle = Strings.L1.Title;
    public string nextScene = "Level2_RijalAlmaa";
    public AudioClip music;
    public AudioClip ambience;                // optional, loops under the music; null = silence
    public AudioClip endingMusic;             // optional (level 3): starts with the ending cutscene
    [TextArea] public string[] hints;
    public string introSpeaker = Strings.Rafeef;
    [TextArea] public string[] introLines;
    public PlayableDirector introCutscene;    // optional (level 1)
    public PlayableDirector endingCutscene;   // optional (level 3)
    public CanvasGroup endingCard;            // optional (level 3): kept visible after the ending cutscene

    public TMP_Text levelLabel;               // HUD top-right: "المرحلة 1"
    public TMP_Text levelTitleText;           // HUD top-right: level title
    public GameObject levelCompletePanel;
    public TMP_Text levelCompleteText;
    [TextArea] public string completeMessage = "";
    public LevelColorRestore restore;         // optional: washed-out scenery that turns vivid on completion

    void Awake()
    {
        I = this;
        if (levelCompletePanel) levelCompletePanel.SetActive(false);
    }

    void Start()
    {
        Txt.Set(levelLabel, Strings.LevelLabel(levelNumber));
        Txt.Set(levelTitleText, levelTitle);
        GameManager.I.SetState(GameState.Exploration);
        GameManager.I.Save(gameObject.scene.name);    // level-start save (see GameManager)
        AudioManager.PlayMusic(music);
        AudioManager.PlayAmbience(ambience);
        if (introCutscene) CutscenePlayer.Play(introCutscene, ShowIntro);
        else ShowIntro();
    }

    void ShowIntro() => DialogUI.I.Show(introSpeaker, introLines);

    public bool Completed { get; private set; }

    // Hooked to MuralPuzzle.onCompleted.
    public void CompleteLevel()
    {
        Completed = true;
        // Progress counts as soon as the mural is restored: "Continue" then starts the next level with this bag.
        if (!string.IsNullOrEmpty(nextScene)) GameManager.I.Save(nextScene);
        AudioManager.PlayMusic(endingMusic);
        GameManager.I.SetState(GameState.Cutscene);
        StartCoroutine(CompleteSequence());
    }

    // After the last shape: the camera pans slowly across the scenery while its colours return, comes back,
    // and a moment later the level-complete panel (or the ending cutscene) appears.
    IEnumerator CompleteSequence()
    {
        yield return new WaitForSeconds(0.8f);                 // the camera has left the mural and settles
        var cam = CameraFollow.I;
        // The colours wipe in from the right edge to the left over `wipe` seconds while the camera pans left over the
        // same time, so what the player sees changes colour as the view slides along.
        float wipe = restore ? restore.seconds : 0f;
        if (restore) restore.Restore();
        if (cam != null)
        {
            Vector3 here = cam.transform.position;
            float y = cam.BaseY;
            cam.Focus(new Vector3(Mathf.Max(cam.minX, here.x - 8f), y, here.z), 5f, 0.55f);
            yield return new WaitForSeconds(Mathf.Max(wipe, 3f) + 0.5f);
            cam.Focus(new Vector3(Mathf.Clamp(PlayerController.I ? PlayerController.I.transform.position.x : here.x, cam.minX, cam.maxX), y, here.z), 5f, 0.9f);
            yield return new WaitForSeconds(1.8f);
            cam.Release();
        }
        else yield return new WaitForSeconds(Mathf.Max(wipe, 2f));
        yield return new WaitForSeconds(1f);                   // a breath before the panel
        if (endingCutscene) CutscenePlayer.Play(endingCutscene, () => { if (endingCard) endingCard.alpha = 1f; ShowCompletePanel(); });
        else ShowCompletePanel();
    }

    void ShowCompletePanel()
    {
        GameManager.I.SetState(GameState.Cutscene);
        Txt.Set(levelCompleteText, completeMessage);
        levelCompletePanel.SetActive(true);
        AudioManager.LevelComplete();
    }

    // Hooked to the button on the level complete panel.
    public void GoNext() => SceneLoader.Load(nextScene);

    // "Keep exploring": closes the panel and gives the player the finished level back.
    public void KeepExploring()
    {
        levelCompletePanel.SetActive(false);
        if (endingCard) endingCard.alpha = 0f;
        GameManager.I.SetState(GameState.Exploration);
        // Tell the player where the way on is, so leaving is never a guess.
        DialogUI.I.ShowMessage(nextScene == "MainMenu" ? Strings.ExploreHintMenu : Strings.ExploreHint);
    }
}
