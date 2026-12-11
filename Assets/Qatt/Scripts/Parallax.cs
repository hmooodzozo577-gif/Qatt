using UnityEngine;

// factor 0 = moves with the world, 1 = stays fixed to the camera.
// Runs after CameraFollow (both use LateUpdate) so the background never lags a frame behind.
[DefaultExecutionOrder(100)]
public class Parallax : MonoBehaviour
{
    [Range(0f, 1f)] public float factor = 0.5f;
    Transform cam;
    Vector3 start;
    float camStartX;

    void Start()
    {
        if (Camera.main == null) { enabled = false; return; }
        cam = Camera.main.transform;
        start = transform.position;
        camStartX = cam.position.x;
    }

    void LateUpdate()
    {
        float d = (cam.position.x - camStartX) * factor;
        transform.position = new Vector3(start.x + d, start.y, start.z);
    }
}
