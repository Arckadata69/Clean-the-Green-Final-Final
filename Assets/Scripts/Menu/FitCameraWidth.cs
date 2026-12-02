using UnityEngine;

[RequireComponent(typeof(Camera))]
public class FitCameraWidth : MonoBehaviour
{
    public float targetWidth = 10f; // world units visible horizontally

    void Start() { Fit(); }

    void Fit()
    {
        Camera cam = GetComponent<Camera>();
        cam.orthographicSize = targetWidth / (2f * cam.aspect);
    }
}