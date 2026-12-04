using UnityEngine;
using UnityEngine.EventSystems;

// Put on the "Sunray" sprite. Spins it and makes it block clicks behind it (acts as the Blocker).
[RequireComponent(typeof(SpriteRenderer))]
public class SunraySpin : MonoBehaviour, IPointerDownHandler, IPointerClickHandler
{
    [Header("Spin")]
    [Tooltip("Degrees per second. Negative = spin the other way.")]
    public float spinSpeed = 20f;

    [Header("Pulse (optional)")]
    public bool pulse = false;
    [Tooltip("How much it grows/shrinks (0.1 = +-10%).")]
    public float pulseAmount = 0.08f;
    [Tooltip("Pulses per second.")]
    public float pulseSpeed = 0.5f;

    [Header("Fade In (each time it's shown)")]
    public bool fadeIn = true;
    public float fadeDuration = 0.25f;
    [Range(0f, 1f)] public float maxAlpha = 1f;

    [Header("Blocker")]
    [Tooltip("Blocks clicks on anything behind it (trash, buttons).")]
    public bool blockClicks = true;
    [Tooltip("Collider size in local units. Keep it larger than the screen, even when rotated.")]
    public float blockerSize = 40f;

    [Header("Options")]
    [Tooltip("Keeps spinning even if Time.timeScale = 0.")]
    public bool useUnscaledTime = true;

    SpriteRenderer sr;
    Vector3 baseScale;
    float fadeT;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;

        if (blockClicks)
        {
            var col = GetComponent<BoxCollider2D>();
            if (col == null) col = gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = Vector2.one * blockerSize;
            col.offset = Vector2.zero;
        }
    }

    void OnEnable()
    {
        fadeT = 0f;
        SetAlpha(fadeIn ? 0f : maxAlpha);
    }

    void Update()
    {
        float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

        transform.Rotate(0f, 0f, spinSpeed * dt);

        if (pulse)
        {
            float t = useUnscaledTime ? Time.unscaledTime : Time.time;
            float s = 1f + Mathf.Sin(t * pulseSpeed * Mathf.PI * 2f) * pulseAmount;
            transform.localScale = baseScale * s;
        }

        if (fadeIn && fadeT < 1f)
        {
            fadeT = Mathf.Min(1f, fadeT + dt / Mathf.Max(0.01f, fadeDuration));
            SetAlpha(fadeT * maxAlpha);
        }
    }

    void SetAlpha(float a)
    {
        Color c = sr.color;
        c.a = a;
        sr.color = c;
    }

    // Receiving the event is what stops it reaching things behind.
    public void OnPointerDown(PointerEventData eventData) { }
    public void OnPointerClick(PointerEventData eventData) { }
}