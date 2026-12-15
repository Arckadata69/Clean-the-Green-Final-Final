using System.Collections;
using UnityEngine;

public class TrashPopEffect : MonoBehaviour
{
    [Header("Balloon Pop Settings")]
    [SerializeField] float popDuration = 0.18f;
    [SerializeField] float peakScaleMultiplier = 4.55f;
    [SerializeField] float peakPoint = 0.35f;

    [Header("Ripple Ring Settings")]
    [SerializeField] bool spawnRipple = true;
    [SerializeField] Sprite customRippleSprite;
    [SerializeField] Color rippleColor = Color.white;
    [SerializeField] float rippleDuration = 0.28f;
    [SerializeField] float rippleStartScale = 0.35f;
    [SerializeField] float rippleEndScale = 3f;
    [SerializeField] int rippleSortingOffset = 1;

    bool triggered;

    public void PlayPopAndDestroy()
    {
        if (triggered) return;
        triggered = true;

        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        var anim = GetComponent<Animator>();
        if (anim != null) anim.enabled = false;

        if (spawnRipple)
            SpawnRipple();

        StartCoroutine(PopRoutine());
    }

    void SpawnRipple()
    {
        var go = new GameObject("TrashPickupRipple");
        go.transform.position = transform.position;
        go.transform.localScale = Vector3.one * rippleStartScale;

        var rippleSr = go.AddComponent<SpriteRenderer>();
        var parentSr = GetComponent<SpriteRenderer>();

        if (customRippleSprite != null)
            rippleSr.sprite = customRippleSprite;
        else if (parentSr != null)
            rippleSr.sprite = parentSr.sprite;

        rippleSr.color = rippleColor;

        if (parentSr != null)
        {
            rippleSr.sortingLayerID = parentSr.sortingLayerID;
            rippleSr.sortingOrder = parentSr.sortingOrder + rippleSortingOffset;
        }

        StartCoroutine(AnimateRipple(go.transform, rippleSr));
    }

    IEnumerator AnimateRipple(Transform rippleTrans, SpriteRenderer rippleSr)
    {
        float dur = Mathf.Max(0.05f, rippleDuration);
        float elapsed = 0f;
        Color startCol = rippleSr != null ? rippleSr.color : Color.white;

        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);

            float scale = Mathf.Lerp(rippleStartScale, rippleEndScale, 1f - (1f - t) * (1f - t));
            if (rippleTrans != null)
                rippleTrans.localScale = Vector3.one * scale;

            if (rippleSr != null)
            {
                Color c = startCol;
                c.a = Mathf.Lerp(startCol.a, 0f, t);
                rippleSr.color = c;
            }

            yield return null;
        }

        if (rippleTrans != null)
            Destroy(rippleTrans.gameObject);
    }

    IEnumerator PopRoutine()
    {
        Vector3 startScale = transform.localScale;
        if (startScale.sqrMagnitude < 0.0001f)
            startScale = Vector3.one;

        var sr = GetComponent<SpriteRenderer>();
        Color startColor = sr != null ? sr.color : Color.white;
        float dur = Mathf.Max(0.05f, popDuration);
        float peak = Mathf.Clamp(peakPoint, 0.05f, 0.9f);

        float elapsed = 0f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);

            float scaleFactor;
            if (t < peak)
            {
                float p = t / peak;
                scaleFactor = Mathf.Lerp(1f, peakScaleMultiplier, 1f - (1f - p) * (1f - p));
            }
            else
            {
                float p = (t - peak) / (1f - peak);
                scaleFactor = Mathf.Lerp(peakScaleMultiplier, 0f, p * p);
            }

            transform.localScale = startScale * scaleFactor;

            if (sr != null)
            {
                Color c = startColor;
                c.a = Mathf.Lerp(startColor.a, 0f, t * t);
                sr.color = c;
            }

            yield return null;
        }

        Destroy(gameObject);
    }
}