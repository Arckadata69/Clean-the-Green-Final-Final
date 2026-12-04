using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ButtonPngClickEffect : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    public enum PulseMode
    {
        PunchOutAndBack,
        SquashDownAndPop
    }

    [Header("Target (what changes sprite)")]
    [Tooltip("Leave empty to use the SpriteRenderer / Image on this GameObject.")]
    [SerializeField] private SpriteRenderer targetRenderer;

    [Header("Single Clicked (Sprite Swap)")]
    [Tooltip("PNG sprite, OR drag a SpriteRenderer below instead (its current sprite is used).")]
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite pressedSprite;
    [SerializeField] private SpriteRenderer normalRenderer;
    [SerializeField] private SpriteRenderer pressedRenderer;
    [SerializeField] private float clickFlashDuration = 0.12f;

    [Header("Optional Multi-Frame Sequence")]
    [Tooltip("Leave both empty to use just Normal + Pressed above.")]
    [SerializeField] private Sprite[] clickFrameSprites;
    [Tooltip("SpriteRenderers whose sprites are played in order after the PNG frames.")]
    [SerializeField] private SpriteRenderer[] clickFrameRenderers;
    [SerializeField] private float frameInterval = 0.05f;

    [Tooltip("Hide the helper SpriteRenderers above in-game so they don't draw on top of the button.")]
    [SerializeField] private bool hideHelperRenderers = true;

    [Header("Optional Pulse Animation")]
    [SerializeField] private bool enablePulseAnimation = true;
    [Tooltip("Leave empty to pulse this GameObject's Transform.")]
    [SerializeField] private Transform pulseTarget;
    [SerializeField] private PulseMode pulseMode = PulseMode.PunchOutAndBack;
    [SerializeField] private float pulseScaleMultiplier = 1.15f;
    [SerializeField] [Min(0.02f)] private float pulseDuration = 0.14f;

    [Header("World 2D Object Support")]
    [SerializeField] private bool supportWorldMouseDown = true;

    private Image uiImage;
    private SpriteRenderer worldSpriteRenderer;
    private Button uiButton;
    private Coroutine spriteRoutine;
    private Coroutine pulseRoutine;
    private Vector3 baseScale;
    private Sprite[] frames = new Sprite[0];

    void Awake()
    {
        uiImage = GetComponent<Image>();
        worldSpriteRenderer = targetRenderer != null ? targetRenderer : GetComponent<SpriteRenderer>();
        uiButton = GetComponent<Button>();

        if (pulseTarget == null)
        {
            pulseTarget = transform;
        }
        baseScale = pulseTarget.localScale;

        ResolveSprites();

        Sprite current = GetCurrentSprite();
        if (normalSprite == null && current != null)
        {
            normalSprite = current;
        }

        if (uiButton != null)
        {
            uiButton.onClick.AddListener(TriggerClickPng);
        }
    }

    // Take sprites from the dragged SpriteRenderers when no PNG was assigned.
    void ResolveSprites()
    {
        if (normalSprite == null && normalRenderer != null) normalSprite = normalRenderer.sprite;
        if (pressedSprite == null && pressedRenderer != null) pressedSprite = pressedRenderer.sprite;

        var list = new List<Sprite>();
        if (clickFrameSprites != null)
            foreach (var s in clickFrameSprites) if (s != null) list.Add(s);
        if (clickFrameRenderers != null)
            foreach (var r in clickFrameRenderers) if (r != null && r.sprite != null) list.Add(r.sprite);
        frames = list.ToArray();

        if (hideHelperRenderers)
        {
            Hide(normalRenderer);
            Hide(pressedRenderer);
            if (clickFrameRenderers != null)
                foreach (var r in clickFrameRenderers) Hide(r);
        }
    }

    void Hide(SpriteRenderer r)
    {
        if (r != null && r != worldSpriteRenderer) r.enabled = false;
    }

    void OnDestroy()
    {
        if (uiButton != null)
        {
            uiButton.onClick.RemoveListener(TriggerClickPng);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (frames.Length > 0) return;
        if (pressedSprite != null)
        {
            SetSprite(pressedSprite);
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (frames.Length > 0) return;
        if (normalSprite != null)
        {
            SetSprite(normalSprite);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (uiButton != null) return;
        // World sprites already fire from OnMouseDown; don't play the effect twice.
        if (uiImage == null && worldSpriteRenderer != null && supportWorldMouseDown) return;
        TriggerClickPng();
    }

    void OnMouseDown()
    {
        if (!supportWorldMouseDown || uiButton != null) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        TriggerClickPng();
    }

    public void TriggerClickPng()
    {
        if (!gameObject.activeInHierarchy) return;

        if (spriteRoutine != null)
        {
            StopCoroutine(spriteRoutine);
        }

        if (frames.Length > 0)
        {
            spriteRoutine = StartCoroutine(PlayFrameSequence());
        }
        else if (pressedSprite != null)
        {
            spriteRoutine = StartCoroutine(FlashPressedSprite());
        }

        if (enablePulseAnimation)
        {
            PlayPulseAnimation();
        }
    }

    public void PlayPulseAnimation()
    {
        if (!gameObject.activeInHierarchy || pulseTarget == null) return;

        if (pulseRoutine != null)
        {
            StopCoroutine(pulseRoutine);
        }

        pulseRoutine = StartCoroutine(PulseRoutine());
    }

    private IEnumerator FlashPressedSprite()
    {
        SetSprite(pressedSprite);
        yield return new WaitForSecondsRealtime(clickFlashDuration);

        if (normalSprite != null)
        {
            SetSprite(normalSprite);
        }

        spriteRoutine = null;
    }

    private IEnumerator PlayFrameSequence()
    {
        for (int i = 0; i < frames.Length; i++)
        {
            SetSprite(frames[i]);
            yield return new WaitForSecondsRealtime(frameInterval);
        }

        if (normalSprite != null)
        {
            SetSprite(normalSprite);
        }

        spriteRoutine = null;
    }

    private IEnumerator PulseRoutine()
    {
        float halfDuration = Mathf.Max(0.01f, pulseDuration * 0.5f);
        float targetFactor = pulseMode == PulseMode.SquashDownAndPop
            ? Mathf.Min(pulseScaleMultiplier, 0.99f)
            : pulseScaleMultiplier;

        Vector3 peakScale = baseScale * targetFactor;
        Vector3 currentStart = pulseTarget.localScale;

        float elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / halfDuration);
            pulseTarget.localScale = Vector3.Lerp(currentStart, peakScale, t);
            yield return null;
        }

        pulseTarget.localScale = peakScale;

        elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / halfDuration);
            pulseTarget.localScale = Vector3.Lerp(peakScale, baseScale, t);
            yield return null;
        }

        pulseTarget.localScale = baseScale;
        pulseRoutine = null;
    }

    private Sprite GetCurrentSprite()
    {
        if (worldSpriteRenderer != null) return worldSpriteRenderer.sprite;
        if (uiImage != null) return uiImage.sprite;
        return null;
    }

    private void SetSprite(Sprite sprite)
    {
        if (worldSpriteRenderer != null)
        {
            worldSpriteRenderer.sprite = sprite;
        }
        else if (uiImage != null)
        {
            uiImage.sprite = sprite;
        }
    }
}