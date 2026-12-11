using System;
using UnityEngine.Playables;

public static class CutscenePlayer
{
    // The PlayableDirector must have Wrap Mode = None and Play On Awake = off.
    public static void Play(PlayableDirector director, Action done)
    {
        if (director == null || director.playableAsset == null) { done?.Invoke(); return; }
        GameManager.I.SetState(GameState.Cutscene);
        void Handler(PlayableDirector d)
        {
            director.stopped -= Handler;
            GameManager.I.SetState(GameState.Exploration);
            done?.Invoke();
        }
        director.stopped += Handler;
        director.Play();
    }
}
