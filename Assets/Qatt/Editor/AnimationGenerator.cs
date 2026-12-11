using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class AnimationGenerator
{
    const string Dir = "Assets/Qatt/Animations";

    [MenuItem("Qatt/3 Generate Character Animations")]
    public static void Generate()
    {
        Directory.CreateDirectory(Dir);
        AssetDatabase.Refresh();
        foreach (var f in new[] { "Idle.anim", "Walk.anim", "Character.controller", "Sparkle.anim", "Sparkle.controller" })
            AssetDatabase.DeleteAsset($"{Dir}/{f}");

        var idle = new AnimationClip { name = "Idle" };
        idle.SetCurve("Visual", typeof(Transform), "m_LocalScale.y",
            new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.75f, 1.03f), new Keyframe(1.5f, 1f)));
        Loop(idle);

        var walk = new AnimationClip { name = "Walk" };
        walk.SetCurve("Visual", typeof(Transform), "m_LocalPosition.y",
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.2f, 0.08f), new Keyframe(0.4f, 0f)));
        walk.SetCurve("Visual", typeof(Transform), "localEulerAnglesRaw.z",
            new AnimationCurve(new Keyframe(0f, -4f), new Keyframe(0.2f, 4f), new Keyframe(0.4f, -4f)));
        Loop(walk);

        AssetDatabase.CreateAsset(idle, $"{Dir}/Idle.anim");
        AssetDatabase.CreateAsset(walk, $"{Dir}/Walk.anim");

        var ctrl = AnimatorController.CreateAnimatorControllerAtPath($"{Dir}/Character.controller");
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        var sm = ctrl.layers[0].stateMachine;
        var sIdle = sm.AddState("Idle"); sIdle.motion = idle;
        var sWalk = sm.AddState("Walk"); sWalk.motion = walk;
        sm.defaultState = sIdle;

        var toWalk = sIdle.AddTransition(sWalk);
        toWalk.hasExitTime = false; toWalk.duration = 0.1f;
        toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

        var toIdle = sWalk.AddTransition(sIdle);
        toIdle.hasExitTime = false; toIdle.duration = 0.1f;
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        // Looping pulse for the sparkles near the big mural (Ending cutscene, level 3).
        var sparkle = new AnimationClip { name = "Sparkle" };
        var pulse = new AnimationCurve(new Keyframe(0f, 0.2f), new Keyframe(0.4f, 0.3f), new Keyframe(0.8f, 0.2f));
        sparkle.SetCurve("", typeof(Transform), "m_LocalScale.x", pulse);
        sparkle.SetCurve("", typeof(Transform), "m_LocalScale.y", pulse);
        Loop(sparkle);
        AssetDatabase.CreateAsset(sparkle, $"{Dir}/Sparkle.anim");
        var sparkleCtrl = AnimatorController.CreateAnimatorControllerAtPath($"{Dir}/Sparkle.controller");
        sparkleCtrl.layers[0].stateMachine.AddState("Pulse").motion = sparkle;

        AssetDatabase.SaveAssets();
    }

    static void Loop(AnimationClip clip)
    {
        var s = AnimationUtility.GetAnimationClipSettings(clip);
        s.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, s);
    }
}
