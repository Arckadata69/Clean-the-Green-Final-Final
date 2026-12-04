using System.Collections;
using UnityEngine;

public class TrashPopEffect : MonoBehaviour
{
    [Header("Balloon Pop Settings")]
    [SerializeField] float popDuration = 0.18f;
    [SerializeField] float peakScaleMultiplier = 1.38f;
    [SerializeField] float peakPoint = 0.35f; // 0..1 when it hits max swell before snapping shut

    [Header("Ripple Ring Settings")]
    [SerializeField] bool spawnRipple = true;
    [SerializeField] Sprite customRippleSprite; // Optional: leave empty for auto-generated ring
    [SerializeField] Color rippleColor = new Color(1f, 1f, 1f, 0.85f);
    [SerializeField] float rippleDuration = 0.28f;
    [SerializeField] float rippleStartScale = 0.35f;
    [SerializeField] float rippleEndScale = 1.65f;
    [SerializeField] int rippleSortingOffset = 1;

    static Sprite cachedProceduralRing;
    bool isPopping;

    /// <summary>
    /// Call this when the player taps/collects the trash.
    /// Disables colliders immediately so it can't be double-collected during the pop.
    /// </summary>
    public void PlayPopAndDestroy()
    {
        if (isPopping) return;
        isPopping = true;

        // Prevent double taps while popping
        foreach (var col in GetComponentsInChildren<Collider2D>())
            col.enabled = false;

        StartCoroutine(PopRoutine());
    }

    IEnumerator PopRoutine()
    {
        var sr = GetComponentInChildren<SpriteRenderer>();
        Vector3 startScale = transform.localScale;
        Color startColor = sr != null ? sr.color : Color.white;

        if (spawnRipple)
            SpawnRipple(sr);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, popDuration);
            float clamped = Mathf.Clamp01(t);

            float scaleFactor;
            if (clamped < peakPoint)
            {
                // Quick balloon inflation
                float p = clamped / peakPoint;
                float easeOut = 1f - (1f - p) * (1f - p);
                scaleFactor = Mathf.Lerp(1f, peakScaleMultiplier, easeOut);
            }
            else
            {
                // Fast snap shrink to 0
                float p = (clamped - peakPoint) / (1f - peakPoint);
                float easeIn = p * p;
                scaleFactor = Mathf.Lerp(peakScaleMultiplier, 0f, easeIn);
            }

            transform.localScale = startScale * scaleFactor;

            if (sr != null)
            {
                Color c = startColor;
                c.a = Mathf.Lerp(startColor.a, 0f, clamped * clamped);
                sr.color = c;
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    void SpawnRipple(SpriteRenderer sourceRenderer)
    {
        var rippleObj = new GameObject("PopRipple");
        rippleObj.transform.position = transform.position;

        var ringRenderer = rippleObj.AddComponent<SpriteRenderer>();
        ringRenderer.sprite = customRippleSprite != null ? customRippleSprite : GetOrCreateRingSprite();
        ringRenderer.color = rippleColor;

        if (sourceRenderer != null)
        {
            ringRenderer.sortingLayerID = sourceRenderer.sortingLayerID;
            ringRenderer.sortingOrder = sourceRenderer.sortingOrder + rippleSortingOffset;
        }

        var runner = rippleObj.AddComponent<RippleRunner>();
        runner.Init(rippleDuration, rippleStartScale, rippleEndScale, rippleColor);
    }

    static Sprite GetOrCreateRingSprite()
    {
        if (cachedProceduralRing != null) return cachedProceduralRing;

        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point, // Crisp pixel edges to match your art style
            wrapMode = TextureWrapMode.Clamp
        };

        float center = (size - 1) * 0.5f;
        float outerRadius = size * 0.46f;
        float innerRadius = size * 0.36f;

        Color clear = new Color(1f, 1f, 1f, 0f);
        Color solid = Color.white;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                tex.SetPixel(x, y, (dist <= outerRadius && dist >= innerRadius) ? solid : clear);
            }
        }

        tex.Apply();
        cachedProceduralRing = Sprite.Create(
            tex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            32f
        );
        return cachedProceduralRing;
    }

    class RippleRunner : MonoBehaviour
    {
        SpriteRenderer sr;
        float duration;
        float startScale;
        float endScale;
        Color baseColor;
        float elapsed;

        public void Init(float dur, float start, float end, Color col)
        {
            sr = GetComponent<SpriteRenderer>();
            duration = Mathf.Max(0.01f, dur);
            startScale = start;
            endScale = end;
            baseColor = col;
            transform.localScale = Vector3.one * startScale;
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float easeOut = 1f - (1f - t) * (1f - t);

            transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, easeOut);

            if (sr != null)
            {
                Color c = baseColor;
                c.a = Mathf.Lerp(baseColor.a, 0f, t);
                sr.color = c;
            }

            if (t >= 1f)
                Destroy(gameObject);
        }
    }
}