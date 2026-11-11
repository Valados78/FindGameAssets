using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFitter : MonoBehaviour
{
    [SerializeField] private SpriteRenderer background;
    private Camera cam;
    private int width = -1, height = -1;
    private Bounds lastBounds;
    private float lastAspect = -1;
    public Bounds VisibleBounds { get; private set; }
    public event System.Action ViewChanged;

    private void Awake() => cam = GetComponent<Camera>();
    public void SetBackground(SpriteRenderer value) { background = value; Fit(); }

    private void LateUpdate()
    {
        if (background != null && cam != null && (width != Screen.width || height != Screen.height || lastAspect != cam.aspect || lastBounds != background.bounds)) Fit();
    }

    public void Fit()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (background == null || background.sprite == null || cam.pixelHeight <= 0) return;
        width = Screen.width;
        height = Screen.height;
        lastBounds = background.bounds;
        lastAspect = cam.aspect;
        if (lastBounds.size.x <= 0 || lastBounds.size.y <= 0 || lastAspect <= 0) return;
        cam.orthographic = true;
        // Cover: preserve the illustration's proportions and crop excess edges.
        cam.orthographicSize = Mathf.Min(lastBounds.extents.y, lastBounds.extents.x / lastAspect);
        transform.position = new Vector3(lastBounds.center.x, lastBounds.center.y, transform.position.z);
        VisibleBounds = new Bounds(lastBounds.center, new Vector3(cam.orthographicSize * 2 * lastAspect, cam.orthographicSize * 2, 0));
        ViewChanged?.Invoke();
    }
}
