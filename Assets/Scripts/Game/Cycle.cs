using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Attach to BG (Cycle). Sways left/right and cycles day/night PNGs with a fade.
// Works with a UI Image (RectTransform) or a SpriteRenderer.
public class Sway : MonoBehaviour
{
    [System.Serializable]
    public class Stage
    {
        public string name = "Day";
        public Sprite sprite;
        [Tooltip("Seconds this stage stays fully visible.")]
        public float holdDuration = 10f;
    }

    [Header("Sway")]
    public bool swayEnabled = true;
    [Tooltip("Distance from the start position to each edge (left and right).")]
    public float distance = 50f;
    [Tooltip("Slide speed in units (pixels for UI) per second.")]
    public float speed = 20f;
    [Tooltip("Start by moving right (on) or left (off).")]
    public bool startMovingRight = true;
    [Tooltip("Slow down smoothly at each edge before reversing.")]
    public bool easeAtEdges = false;

    [Header("Day / Night Cycle")]
    public bool cycleEnabled = true;
    [Tooltip("Order of stages, e.g. Day, Evening, Night, Dawn.")]
    public Stage[] stages;
    [Tooltip("Seconds to fade between stages.")]
    public float fadeDuration = 2f;
    [Tooltip("Number of full cycles through all stages. 0 = loop forever.")]
    public int cycles = 0;
    [Tooltip("Index of the stage to start on.")]
    public int startStage = 0;

    [Header("Options")]
    public bool useUnscaledTime = false;

    RectTransform rect;
    Image baseImage, overlayImage;
    SpriteRenderer baseSr, overlaySr;
    Vector3 startPos;
    Vector2 startAnchored;

    float Dt => useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        startPos = transform.localPosition;
        if (rect) startAnchored = rect.anchoredPosition;

        baseImage = GetComponent<Image>();
        baseSr = GetComponent<SpriteRenderer>();
        BuildOverlay();
    }

    void Start()
    {
        if (cycleEnabled && stages != null && stages.Length > 0)
            StartCoroutine(CycleRoutine());
    }

    void Update()
    {
        if (!swayEnabled) return;

        // Constant-speed slide that reverses when it reaches either edge.
        float t = (useUnscaledTime ? Time.unscaledTime : Time.time) * speed + distance;
        float u = Mathf.PingPong(t, distance * 2f) / Mathf.Max(0.0001f, distance * 2f); // 0..1
        if (easeAtEdges) u = Mathf.SmoothStep(0f, 1f, u);
        float offset = (u * 2f - 1f) * distance;
        if (!startMovingRight) offset = -offset;

        if (rect) rect.anchoredPosition = startAnchored + new Vector2(offset, 0f);
        else transform.localPosition = startPos + new Vector3(offset, 0f, 0f);
    }

    // Child layer used to crossfade into the next sprite.
    void BuildOverlay()
    {
        GameObject go = new GameObject("Fade Overlay");
        go.transform.SetParent(transform, false);

        if (baseImage)
        {
            RectTransform r = go.AddComponent<RectTransform>();
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            overlayImage = go.AddComponent<Image>();
            overlayImage.raycastTarget = false;
            overlayImage.preserveAspect = baseImage.preserveAspect;
            overlayImage.type = baseImage.type;
            SetAlpha(overlayImage, 0f);
        }
        else if (baseSr)
        {
            overlaySr = go.AddComponent<SpriteRenderer>();
            overlaySr.sortingLayerID = baseSr.sortingLayerID;
            overlaySr.sortingOrder = baseSr.sortingOrder + 1;
            overlaySr.drawMode = baseSr.drawMode;
            overlaySr.size = baseSr.size;
            SetAlpha(overlaySr, 0f);
        }
    }

    IEnumerator CycleRoutine()
    {
        int index = Mathf.Clamp(startStage, 0, stages.Length - 1);
        SetBase(stages[index].sprite);

        int completed = 0;
        while (cycles <= 0 || completed < cycles)
        {
            yield return Wait(stages[index].holdDuration);

            int next = (index + 1) % stages.Length;
            yield return Fade(stages[next].sprite);

            // wrapping back to the first stage counts as one full cycle
            if (next == Mathf.Clamp(startStage, 0, stages.Length - 1))
                completed++;
            index = next;
        }
    }

    IEnumerator Wait(float seconds)
    {
        float t = 0f;
        while (t < seconds) { t += Dt; yield return null; }
    }

    IEnumerator Fade(Sprite next)
    {
        SetOverlay(next);
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Dt;
            SetOverlayAlpha(Mathf.Clamp01(t / Mathf.Max(0.0001f, fadeDuration)));
            yield return null;
        }
        SetBase(next);
        SetOverlayAlpha(0f);
    }

    void SetBase(Sprite s)
    {
        if (baseImage) baseImage.sprite = s;
        else if (baseSr) baseSr.sprite = s;
    }

    void SetOverlay(Sprite s)
    {
        if (overlayImage) overlayImage.sprite = s;
        else if (overlaySr) overlaySr.sprite = s;
    }

    void SetOverlayAlpha(float a)
    {
        if (overlayImage) SetAlpha(overlayImage, a);
        else if (overlaySr) SetAlpha(overlaySr, a);
    }

    static void SetAlpha(Graphic g, float a) { Color c = g.color; c.a = a; g.color = c; }
    static void SetAlpha(SpriteRenderer s, float a) { Color c = s.color; c.a = a; s.color = c; }
}