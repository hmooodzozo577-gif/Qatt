using System.Collections.Generic;
using UnityEngine;

// Stops the player from walking past this x position while the component is enabled.
public class PathBlocker : MonoBehaviour
{
    static readonly List<PathBlocker> active = new List<PathBlocker>();
    public float stopDistance = 1.2f;

    void OnEnable() { active.Add(this); }
    void OnDisable() { active.Remove(this); }

    public static float Clamp(float fromX, float toX)
    {
        float result = toX;
        foreach (var b in active)
        {
            float bx = b.transform.position.x;
            if (fromX < bx && result > bx - b.stopDistance) result = Mathf.Min(result, bx - b.stopDistance);
            else if (fromX > bx && result < bx + b.stopDistance) result = Mathf.Max(result, bx + b.stopDistance);
        }
        return result;
    }
}
