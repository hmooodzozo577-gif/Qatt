using UnityEngine;
using UnityEngine.UI;

// Lab 6 task: one button loads the next scene (New Game), one shows a message (About), one ends the game (Quit).
public class MainMenuUI : MonoBehaviour
{
    public string firstLevel = "Level1_Soudah";
    public Button continueButton;
    public GameObject aboutPanel;

    void Start()
    {
        aboutPanel.SetActive(false);
        if (continueButton) continueButton.interactable = GameManager.HasValidSave();
        GameManager.I.SetState(GameState.Exploration);
        AudioManager.PlayMenuMusic();
        AudioManager.PlayAmbience(null);
    }

    public void NewGame()
    {
        GameManager.I.ResetProgress();
        SceneLoader.Load(firstLevel);
    }

    public void Continue()
    {
        if (GameManager.I.LoadSave(out string level)) SceneLoader.Load(level);
        else if (continueButton) continueButton.interactable = false;   // the save was missing or invalid
    }

    public void ShowAbout() => aboutPanel.SetActive(true);
    public void HideAbout() => aboutPanel.SetActive(false);

    public void Quit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
