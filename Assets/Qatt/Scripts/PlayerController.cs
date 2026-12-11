using System;
using UnityEngine;

// Rafeef walks with the arrow keys (or A / D) and jumps with Space or the Up arrow.
// Clicking an object still sends her to it (MoveTo); clicking the ground does nothing.
// Input is read only while the game is in the Exploration state, so dialogs, menus, painting and cutscenes
// never move her.
public class PlayerController : MonoBehaviour
{
    public static PlayerController I { get; private set; }

    public float speed = 4f;
    public float minX = -9f, maxX = 25f;
    public float arriveDistance = 0.6f;
    public Transform visual;      // the "Visual/Body" child; flipped to face left/right (Visual itself is animated)
    public Animator animator;     // on the player root; animates the "Visual" child
    public float stepInterval = 0.35f;   // seconds between footstep sounds while walking

    public float jumpSpeed = 8f, gravity = 24f;
    public SpriteRenderer artRenderer;   // optional: the final art renderer, so the jump poses can be shown
    public Sprite[] jumpFrames;          // [0] crouch, [1] in the air

    // Action poses (delivered Rafeef frames): picking something up, pushing the rocks with the branch, handing over the key.
    public Sprite[] pickupFrames, branchFrames, handOverFrames, mixFrames;
    Sprite[] poseFrames;
    float poseStart, poseFps, poseUntil;

    public void PlayPickup() => Pose(pickupFrames, 8f, 0.25f);
    public void PlayBranch() => Pose(branchFrames, 6f, 0.6f);
    public void PlayHandOver() => Pose(handOverFrames, 4f, 0.8f);
    public void PlayMix() => Pose(mixFrames, 6f, 0f);

    void Pose(Sprite[] frames, float fps, float hold)
    {
        if (!artRenderer || frames == null || frames.Length == 0 || airborne) return;
        poseFrames = frames; poseFps = fps; poseStart = Time.time;
        poseUntil = Time.time + frames.Length / fps + hold;
    }

    float targetX;
    bool moving;
    float stepTimer;
    Action onArrive;
    float groundY, velocityY;
    bool airborne;
    float airTime, blockedMessageAt = -10f;

    public bool Airborne => airborne;

    void Awake()
    {
        I = this;
        targetX = transform.position.x;
        groundY = transform.position.y;
    }

    // Walks to x. If a PathBlocker stops the player short of x, "arrive" is replaced by the
    // "something is blocking the path" message, so nothing behind a blocker can be used.
    public void MoveTo(float x, Action arrive = null)
    {
        float wanted = Mathf.Clamp(x, minX, maxX);
        float reachable = Mathf.Clamp(PathBlocker.Clamp(transform.position.x, wanted), minX, maxX);
        bool blocked = Mathf.Abs(reachable - wanted) > arriveDistance + 0.05f;
        targetX = reachable;
        onArrive = blocked ? () => { if (DialogUI.I) DialogUI.I.ShowMessage(Strings.PathBlocked); } : arrive;
        moving = true;
    }

    public void Stop() { moving = false; onArrive = null; SetSpeed(0f); }

    bool CanControl => GameManager.I != null && GameManager.I.State == GameState.Exploration && !SceneLoader.IsLoading;

    void Update()
    {
        float key = CanControl ? Input.GetAxisRaw("Horizontal") : 0f;
        if (CanControl && !airborne && poseUntil < Time.time && DialogUI.KeyConsumedFrame != Time.frameCount
            && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)))
        {
            airborne = true; velocityY = jumpSpeed; airTime = 0f;
            AudioManager.Jump();
        }

        if (Mathf.Abs(key) > 0.1f)
        {
            poseUntil = 0f;                // walking ends an action pose
            if (moving) Stop();            // the keys take over from a click-to-object walk
            WalkBy(Mathf.Sign(key) * speed * Time.deltaTime, Mathf.Sign(key));
        }
        else if (moving) FollowTarget();
        else SetSpeed(0f);

        UpdateJump();
    }

    // One frame of key walking: the PathBlocker and the level limits clamp the step.
    void WalkBy(float dx, float dir)
    {
        float x = transform.position.x;
        float wanted = x + dx;
        float afterBlocker = PathBlocker.Clamp(x, wanted);
        float reachable = Mathf.Clamp(afterBlocker, minX, maxX);
        if (Mathf.Abs(afterBlocker - wanted) > 0.0001f && Time.time - blockedMessageAt > 3f && DialogUI.I != null)
        {
            blockedMessageAt = Time.time;
            DialogUI.I.ShowMessage(Strings.PathBlocked);
        }
        transform.position = new Vector3(reachable, transform.position.y, transform.position.z);
        Face(dir);
        bool advanced = Mathf.Abs(reachable - x) > 0.0001f;
        SetSpeed(advanced ? speed : 0f);
        if (advanced) Step();
    }

    void FollowTarget()
    {
        float dx = targetX - transform.position.x;
        bool close = Mathf.Abs(dx) <= 0.05f || (onArrive != null && Mathf.Abs(dx) <= arriveDistance);
        if (close)
        {
            moving = false;
            SetSpeed(0f);
            var cb = onArrive; onArrive = null;
            cb?.Invoke();
            return;
        }
        float step = Mathf.Sign(dx) * speed * Time.deltaTime;
        if (Mathf.Abs(step) > Mathf.Abs(dx)) step = dx;
        transform.position += new Vector3(step, 0f, 0f);
        Face(dx);
        SetSpeed(speed);
        Step();
    }

    void Face(float dir)
    {
        if (!visual) return;
        var s = visual.localScale;
        s.x = Mathf.Abs(s.x) * (dir < 0 ? -1f : 1f);
        visual.localScale = s;
    }

    void Step()
    {
        if (airborne) return;
        stepTimer -= Time.deltaTime;
        if (stepTimer <= 0f) { AudioManager.Footstep(); stepTimer = stepInterval; }
    }

    void UpdateJump()
    {
        if (!airborne) return;
        airTime += Time.deltaTime;
        velocityY -= gravity * Time.deltaTime;
        var p = transform.position;
        p.y += velocityY * Time.deltaTime;
        if (p.y <= groundY) { p.y = groundY; airborne = false; velocityY = 0f; stepTimer = 0f; }
        transform.position = p;
    }

    // Runs after the Animator, so the jump pose wins over the Idle/Walk sprite while she is in the air.
    void LateUpdate()
    {
        if (artRenderer && poseFrames != null && Time.time < poseUntil && !airborne)
        {
            int idx = Mathf.Min((int)((Time.time - poseStart) * poseFps), poseFrames.Length - 1);
            artRenderer.sprite = poseFrames[idx];
            return;
        }
        if (!airborne || !artRenderer || jumpFrames == null || jumpFrames.Length == 0) return;
        artRenderer.sprite = (airTime < 0.06f || jumpFrames.Length == 1) ? jumpFrames[0] : jumpFrames[jumpFrames.Length - 1];
    }

    void SetSpeed(float s) { if (animator && animator.runtimeAnimatorController) animator.SetFloat("Speed", s); }
}
