using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class CameraConstantSize : MonoBehaviour
{
    [Header("Area that must always stay visible (world units)")]
    [SerializeField] private float targetWidth = 10.8f;
    [SerializeField] private float targetHeight = 19.2f;

    [Header("0 = fit width, 1 = fit height")]
    [Range(0f, 1f)] [SerializeField] private float matchWidthOrHeight = 0.5f;

    [Header("Perspective camera only")]
    [Tooltip("Distance from camera to the playfield. 0 = use abs(Z position).")]
    [SerializeField] private float perspectiveDistance = 0f;

    private Camera cam;
    private int lastW, lastH;
    private float lastMatch, lastTW, lastTH;

    void OnEnable()
    {
        cam = GetComponent<Camera>();
        Apply();
    }

    void Update()
    {
        if (Screen.width != lastW || Screen.height != lastH ||
            !Mathf.Approximately(matchWidthOrHeight, lastMatch) ||
            !Mathf.Approximately(targetWidth, lastTW) ||
            !Mathf.Approximately(targetHeight, lastTH))
        {
            Apply();
        }
    }

    private void Apply()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (cam == null || Screen.height <= 0 || targetWidth <= 0f || targetHeight <= 0f) return;

        lastW = Screen.width;
        lastH = Screen.height;
        lastMatch = matchWidthOrHeight;
        lastTW = targetWidth;
        lastTH = targetHeight;

        float aspect = cam.aspect;

        // Half-height needed to fit the width, and to fit the height
        float halfHeightForWidth = targetWidth / (2f * aspect);
        float halfHeightForHeight = targetHeight / 2f;

        // Logarithmic blend (same as Canvas Scaler)
        float halfHeight = Mathf.Exp(Mathf.Lerp(
            Mathf.Log(halfHeightForWidth),
            Mathf.Log(halfHeightForHeight),
            matchWidthOrHeight));

        if (cam.orthographic)
        {
            cam.orthographicSize = halfHeight;
        }
        else
        {
            float dist = perspectiveDistance > 0f ? perspectiveDistance : Mathf.Abs(transform.position.z);
            if (dist < 0.01f) dist = 10f;
            cam.fieldOfView = 2f * Mathf.Atan(halfHeight / dist) * Mathf.Rad2Deg;
        }
    }
}