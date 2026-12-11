using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneLoader : MonoBehaviour
{
    public static SceneLoader I { get; private set; }

    public GameObject loadingPanel;
    public Slider progressBar;
    public TMP_Text tipText;
    [TextArea] public string[] tips;

    bool loading;
    public static bool IsLoading => I != null && I.loading;

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
        if (loadingPanel) loadingPanel.SetActive(false);
    }

    public static void Load(string sceneName)
    {
        Time.timeScale = 1f;
        if (I == null) { SceneManager.LoadScene(sceneName); return; }
        if (I.loading) return;                      // ignore double clicks on New Game / Continue
        I.StartCoroutine(I.LoadRoutine(sceneName));
    }

    IEnumerator LoadRoutine(string sceneName)
    {
        loading = true;
        if (loadingPanel) loadingPanel.SetActive(true);
        if (tips != null && tips.Length > 0) Txt.Set(tipText, tips[Random.Range(0, tips.Length)]);
        var op = SceneManager.LoadSceneAsync(sceneName);
        if (op == null)
        {
            Debug.LogError($"Scene '{sceneName}' could not be loaded. Is it in File > Build Settings?");
            if (loadingPanel) loadingPanel.SetActive(false);
            loading = false;
            yield break;
        }
        op.allowSceneActivation = false;
        float shown = 0f;
        // Show the bar for at least ~1 second so the loading screen is visible in the presentation.
        while (op.progress < 0.9f || shown < 1f)
        {
            shown = Mathf.MoveTowards(shown, Mathf.Clamp01(op.progress / 0.9f), Time.unscaledDeltaTime);
            if (progressBar) progressBar.value = shown;
            yield return null;
        }
        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;
        if (loadingPanel) loadingPanel.SetActive(false);
        loading = false;
    }
}
