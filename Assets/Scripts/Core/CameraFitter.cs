using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFitter : MonoBehaviour
{
    [SerializeField] private SpriteRenderer background;
    [SerializeField, Min(1)] private float padding = 1.02f;
    private Camera cam;
    private int width = -1, height = -1;
    private Bounds lastBounds;

    private void Awake() => cam = GetComponent<Camera>();
    public void SetBackground(SpriteRenderer value) { background = value; Fit(); }

    private void LateUpdate()
    {
        if (background != null && (width != Screen.width || height != Screen.height || lastBounds != background.bounds)) Fit();
    }

    public void Fit()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (background == null || background.sprite == null || cam.pixelHeight <= 0) return;
        width = Screen.width;
        height = Screen.height;
        lastBounds = background.bounds;
        cam.orthographic = true;
        cam.orthographicSize = Mathf.Max(lastBounds.extents.y, lastBounds.extents.x / cam.aspect) * Mathf.Max(1, padding);
        transform.position = new Vector3(lastBounds.center.x, lastBounds.center.y, transform.position.z);
    }
}
