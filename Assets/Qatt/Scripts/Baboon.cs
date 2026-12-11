using UnityEngine;

// Blocks the trail (PathBlocker) until it is sent after the fig. Then it follows the fig and no
// longer blocks the path or answers clicks.
public class Baboon : MonoBehaviour
{
    public float speed = 3f;
    public PathBlocker blocker;
    public Inspectable inspectable;   // "the baboon stares at me"; switched off once it has left the path
    public Animator animator;
    public Transform visual;          // the "Visual/Body" child; flipped to face the way it walks
    Transform target;

    // Set the first time Rafeef walks up to the baboon (the path stops her) or looks at it.
    public bool Discovered { get; private set; }

    public void GoTo(Transform t)
    {
        Discovered = true;
        target = t;
        AudioManager.Baboon();
        if (blocker) blocker.enabled = false;
        if (inspectable) inspectable.enabled = false;
    }

    void Update()
    {
        if (!Discovered && blocker && blocker.enabled && PlayerController.I != null)
        {
            // Close to where the blocker stops her: she sees the baboon and says so (the lines also point at the fig tree).
            float stop = transform.position.x - blocker.stopDistance;
            if (PlayerController.I.transform.position.x > stop - 0.5f && GameManager.I != null && GameManager.I.State == GameState.Exploration)
            {
                Discovered = true;
                if (inspectable) inspectable.Interact(ItemId.None);
            }
        }
        if (!target) return;
        Vector3 p = transform.position;
        float x = Mathf.MoveTowards(p.x, target.position.x, speed * Time.deltaTime);
        if (animator && animator.runtimeAnimatorController)
            animator.SetFloat("Speed", Mathf.Abs(x - p.x) > 0.001f ? speed : 0f);
        if (visual && Mathf.Abs(x - p.x) > 0.001f)
        {
            var s = visual.localScale;
            s.x = Mathf.Abs(s.x) * (x < p.x ? -1f : 1f);
            visual.localScale = s;
        }
        transform.position = new Vector3(x, p.y, p.z);
    }
}
