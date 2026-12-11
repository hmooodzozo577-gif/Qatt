using UnityEngine;

public class PauseMenu : MonoBehaviour
{
    public GameObject panel;
    bool paused;
    GameState before;

    void Start() { panel.SetActive(false); }

    // Esc is ignored while the next scene loads, so it cannot freeze time for the new level.
    // Esc first goes back one step (close settings / notebook / mixing, leave the mural), and only then pauses.
    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape) || SceneLoader.IsLoading) return;
        if (MenuFocus.TryBack()) return;
        if (!paused && GameManager.I.State == GameState.Painting)
        {
            var pal = GetComponent<PaletteUI>();
            if (pal != null) { pal.Back(); return; }
        }
        Toggle();
    }

    public void Toggle()
    {
        if (!paused && GameManager.I.State == GameState.Cutscene) return;
        paused = !paused;
        panel.SetActive(paused);
        Time.timeScale = paused ? 0f : 1f;
        if (paused) { before = GameManager.I.State; GameManager.I.SetState(GameState.Paused); }
        else GameManager.I.SetState(before);
    }

    public void ToMainMenu() { Time.timeScale = 1f; SceneLoader.Load("MainMenu"); }

    public void Quit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
