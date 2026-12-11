using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public static CameraFollow I { get; private set; }

    public Transform target;
    public float minX = -1f, maxX = 16f;
    public float smooth = 5f;

    Camera cam;
    float baseSize, baseY;
    bool focusing;
    Vector3 focusPos;
    float focusSize, focusSmooth = -1f;
    public float BaseY => baseY;

    void Awake()
    {
        I = this;
        cam = GetComponent<Camera>();
        baseSize = cam.orthographicSize;
        baseY = transform.position.y;
    }

    void LateUpdate()
    {
        Vector3 p = transform.position;
        Vector3 goal;
        float size;
        if (focusing) { goal = new Vector3(focusPos.x, focusPos.y, p.z); size = focusSize; }
        else
        {
            float x = target ? Mathf.Clamp(target.position.x, minX, maxX) : p.x;
            goal = new Vector3(x, baseY, p.z);
            size = baseSize;
        }
        float t = 1f - Mathf.Exp(-(focusing && focusSmooth > 0f ? focusSmooth : smooth) * Time.deltaTime);
        transform.position = Vector3.Lerp(p, goal, t);
        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, size, t);
    }

    public void Focus(Vector3 position, float size, float slowSmooth = -1f) { focusing = true; focusPos = position; focusSize = size; focusSmooth = slowSmooth; }
    public void Release() => focusing = false;
}
