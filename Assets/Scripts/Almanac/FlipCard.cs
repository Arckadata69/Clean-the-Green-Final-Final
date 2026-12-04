using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// Card flip for windows and cards. Two sides: FRONT and BACK.
//
// WINDOW (Almanac / Shop):   front = the window content, back = the "Clean the Green" card back.
//    Open()  -> card back pops in, then flips to reveal the window.
//    Close() -> window flips to the card back, which then shrinks away.
// IN-PLACE FLIP (shop cards, almanac card -> back page):  Flip() / FlipToFront() / FlipToBack().
//
// Put it on the window/card root. Buttons can call Open, Close, Flip from their OnClick.
public class CardFlip : MonoBehaviour
{
    [Header("Sides")]
    [Tooltip("Window content / card face.")]
    public GameObject front;
    [Tooltip("Card back / transition card.")]
    public GameObject back;
    [Tooltip("The object that gets squashed. Empty = this object.")]
    public Transform card;

    [Header("Timing (seconds)")]
    public float flipDuration = 0.35f;
    [Tooltip("Open/Close only: the card back pops in / out.")]
    public float popDuration = 0.2f;
    [Tooltip("Open/Close only: pause on the card back before flipping.")]
    public float holdOnBack = 0.1f;

    [Header("Look")]
    [Range(0.3f, 1f)] public float popStartScale = 0.7f;
    [Tooltip("The card grows slightly in the middle of the flip.")]
    public float liftScale = 1.08f;
    [Tooltip("Fade in/out while popping (adds a CanvasGroup if missing).")]
    public bool fade = true;
    public bool startOnFront = true;

    [Header("Events")]
    public UnityEvent onOpened;
    public UnityEvent onClosed;

    public bool IsFlipping { get; private set; }
    public bool IsFront { get; private set; }

    Vector3 baseScale;
    CanvasGroup group;
    SpriteRenderer[] sprites;   // sprites don't follow a CanvasGroup, so fade them directly
    float[] spriteAlpha;
    bool inited;

    void Init()
    {
        if (inited) return;
        inited = true;
        if (card == null) card = transform;
        baseScale = card.localScale;
        if (fade)
        {
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            sprites = GetComponentsInChildren<SpriteRenderer>(true);
            spriteAlpha = new float[sprites.Length];
            for (int i = 0; i < sprites.Length; i++) spriteAlpha[i] = sprites[i].color.a;
        }
        IsFront = startOnFront;
        SetSide(IsFront);
    }

    void Awake() { Init(); }

    // ---------- Windows ----------

    public void Open()
    {
        Init();
        if (IsFlipping) return;
        gameObject.SetActive(true);
        StartCoroutine(OpenRoutine());
    }

    public void Close()
    {
        Init();
        if (IsFlipping || !gameObject.activeInHierarchy) return;
        StartCoroutine(CloseRoutine());
    }

    IEnumerator OpenRoutine()
    {
        IsFlipping = true;
        IsFront = false;
        SetSide(false);

        // card back pops in
        yield return Run(popDuration, k =>
        {
            float e = EaseOutBack(k);
            SetScale(Mathf.LerpUnclamped(popStartScale, 1f, e), 1f, 1f);
            SetAlpha(Mathf.Clamp01(k * 2f));
        });
        SetScale(1f, 1f, 1f);
        SetAlpha(1f);

        yield return Wait(holdOnBack);
        yield return FlipRoutine(true);

        IsFlipping = false;
        onOpened.Invoke();
    }

    IEnumerator CloseRoutine()
    {
        IsFlipping = true;

        if (IsFront)
        {
            yield return FlipRoutine(false);
            yield return Wait(holdOnBack);
        }

        // card back shrinks away
        yield return Run(popDuration, k =>
        {
            float e = k * k;
            SetScale(Mathf.Lerp(1f, popStartScale, e), 1f, 1f);
            SetAlpha(1f - k);
        });

        SetScale(1f, 1f, 1f);
        SetAlpha(1f);
        IsFlipping = false;
        gameObject.SetActive(false);
        IsFront = startOnFront;
        SetSide(IsFront);
        onClosed.Invoke();
    }

    // ---------- In-place flipping ----------

    public void Flip() { if (!IsFlipping) StartCoroutine(FlipAlone(!IsFront)); }
    public void FlipToFront() { if (!IsFlipping && !IsFront) StartCoroutine(FlipAlone(true)); }
    public void FlipToBack() { if (!IsFlipping && IsFront) StartCoroutine(FlipAlone(false)); }

    IEnumerator FlipAlone(bool toFront)
    {
        Init();
        IsFlipping = true;
        yield return FlipRoutine(toFront);
        IsFlipping = false;
    }

    // ---------- Core ----------

    // squash width to 0, swap sides, expand again
    IEnumerator FlipRoutine(bool toFront)
    {
        float half = Mathf.Max(0.01f, flipDuration * 0.5f);

        yield return Run(half, k =>
        {
            float sx = 1f - k * k;                       // ease in
            SetScale(1f, Mathf.Lerp(1f, liftScale, k), sx * Mathf.Lerp(1f, liftScale, k));
        });

        IsFront = toFront;
        SetSide(toFront);

        yield return Run(half, k =>
        {
            float sx = 1f - (1f - k) * (1f - k);         // ease out
            SetScale(1f, Mathf.Lerp(liftScale, 1f, k), sx * Mathf.Lerp(liftScale, 1f, k));
        });

        SetScale(1f, 1f, 1f);
    }

    // uniform, y, x multipliers on the base scale
    void SetScale(float uniform, float y, float x)
    {
        card.localScale = new Vector3(baseScale.x * uniform * x, baseScale.y * uniform * y, baseScale.z);
    }

    void SetSide(bool showFront)
    {
        if (front) front.SetActive(showFront);
        if (back) back.SetActive(!showFront);
    }

    void SetAlpha(float a)
    {
        if (group != null) group.alpha = a;
        if (sprites == null) return;
        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] == null) continue;
            Color c = sprites[i].color;
            c.a = spriteAlpha[i] * a;
            sprites[i].color = c;
        }
    }

    IEnumerator Run(float duration, System.Action<float> step)
    {
        duration = Mathf.Max(0.01f, duration);
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            step(Mathf.Clamp01(t / duration));
            yield return null;
        }
        step(1f);
    }

    IEnumerator Wait(float seconds)
    {
        float t = 0f;
        while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
    }

    static float EaseOutBack(float k)
    {
        float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(k - 1f, 3f) + c1 * Mathf.Pow(k - 1f, 2f);
    }
}