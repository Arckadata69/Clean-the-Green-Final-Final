using UnityEngine;
using UnityEngine.UI;

// An invisible frame with a FIXED size. The icon (SpriteRenderer or UI Image) is scaled to fit
// inside it with its aspect ratio kept, so every trash/collectible ends up the same size.
//
//   Card
//   └─ IconFrame   (this script; can be a plain empty object)
//      └─ Icon     (SpriteRenderer  -or-  UI Image)
//
// Frame Size is in the frame's own local units (same units as its Transform scale/position).
public class IconFrame : MonoBehaviour
{
    [Header("Frame")]
    public Vector2 frameSize = new Vector2(2f, 2f);
    [Tooltip("Empty space between the frame edge and the icon.")]
    public float padding = 0.1f;

    [Header("Icon (use ONE)")]
    public SpriteRenderer spriteIcon;
    public Image uiIcon;

    [Header("Editor")]
    public bool drawFrameInScene = true;
    public Color frameColor = new Color(0.2f, 0.6f, 1f, 1f);

    void Awake() { Apply(); }
    void OnValidate() { Apply(); }

    public void SetIcon(Sprite sprite)
    {
        if (spriteIcon != null)
        {
            spriteIcon.sprite = sprite;
            spriteIcon.enabled = sprite != null;
        }
        if (uiIcon != null)
        {
            uiIcon.sprite = sprite;
            uiIcon.enabled = sprite != null;
        }
        Apply();
    }

    public void Apply()
    {
        var rt = transform as RectTransform;
        if (rt != null) rt.sizeDelta = frameSize;   // only matters if the frame is a UI object

        float w = Mathf.Max(0.0001f, frameSize.x - padding * 2f);
        float h = Mathf.Max(0.0001f, frameSize.y - padding * 2f);

        if (spriteIcon != null && spriteIcon.sprite != null)
        {
            // Scale so the sprite fits inside w x h, centered on the frame
            Bounds b = spriteIcon.sprite.bounds;
            float s = Mathf.Min(w / Mathf.Max(0.0001f, b.size.x), h / Mathf.Max(0.0001f, b.size.y));
            Transform t = spriteIcon.transform;
            t.localScale = new Vector3(s, s, 1f);
            t.localPosition = new Vector3(-b.center.x * s, -b.center.y * s, t.localPosition.z);
            t.localRotation = Quaternion.identity;
        }

        if (uiIcon != null)
        {
            var ir = uiIcon.rectTransform;
            ir.anchorMin = Vector2.zero;
            ir.anchorMax = Vector2.one;
            ir.offsetMin = new Vector2(padding, padding);
            ir.offsetMax = new Vector2(-padding, -padding);
            uiIcon.preserveAspect = true;
        }
    }

    // The frame is invisible in the game; this draws it in the Scene view.
    void OnDrawGizmos()
    {
        if (!drawFrameInScene) return;
        Vector2 h = frameSize * 0.5f;
        Vector3 a = transform.TransformPoint(new Vector3(-h.x, -h.y, 0f));
        Vector3 b = transform.TransformPoint(new Vector3(-h.x, h.y, 0f));
        Vector3 c = transform.TransformPoint(new Vector3(h.x, h.y, 0f));
        Vector3 d = transform.TransformPoint(new Vector3(h.x, -h.y, 0f));
        Gizmos.color = frameColor;
        Gizmos.DrawLine(a, b); Gizmos.DrawLine(b, c); Gizmos.DrawLine(c, d); Gizmos.DrawLine(d, a);
    }
}