using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Put on your Canvas. 'panel' = full-screen root (dimmer + card), starts hidden.
// 'sunray' = the Sunray blocker object. It is only active while the pop-up is open.
// Click/tap anywhere to close.
public class DiscoveryPopup : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    static float closedAt = -10f;
    // True while open and for a moment after closing, so the closing click can't pick trash.
    public static bool Blocking { get { return IsOpen || Time.unscaledTime - closedAt < 0.15f; } }

    [Header("References")]
    public GameObject panel;
    [Tooltip("The Sunray object (blocker). Hidden at start, shown only while the pop-up is open.")]
    public GameObject sunray;
    [Tooltip("The card itself (scaled during the pop-in).")]
    public RectTransform card;
    [Tooltip("A SpriteRenderer (not a UI Image) that shows the trash sprite.")]
    public SpriteRenderer trashRenderer;
    public TMP_Text titleText;
    public TMP_Text nameText;

    [Header("Text")]
    public string title = "You Discovered!";
    [Tooltip("{0} = trash number, {1} = trash name")]
    public string nameFormat = "Trash no.{0} - {1}";

    [Header("Animation")]
    public float popDuration = 0.3f;
    public float startScale = 0.6f;

    int openedFrame;

    void Awake()
    {
        IsOpen = false;
        closedAt = -10f;
        if (panel) panel.SetActive(false);
        if (sunray) sunray.SetActive(false);   // never blocks clicks at launch
    }

    public void Show(TrashEntry entry, int number)
    {
        if (entry == null || panel == null) return;

        if (titleText) titleText.text = title;
        if (nameText) nameText.text = string.Format(nameFormat, number, entry.name);
        if (trashRenderer) trashRenderer.sprite = entry.sprite;

        panel.SetActive(true);
        if (sunray) sunray.SetActive(true);    // blocker on only while open
        IsOpen = true;
        openedFrame = Time.frameCount;
        StopAllCoroutines();
        StartCoroutine(PopIn());
    }

    void Update()
    {
        if (!IsOpen || Time.frameCount <= openedFrame) return;
        // Close on release so the same click that opened it can't close it.
        bool released =
            (Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame) ||
            (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasReleasedThisFrame);
        if (released) Close();
    }

    public void Close()
    {
        IsOpen = false;
        closedAt = Time.unscaledTime;
        if (panel) panel.SetActive(false);
        if (sunray) sunray.SetActive(false);   // blocker off again
    }

    // Safety net: if this object is disabled/destroyed while open, don't leave the blocker on.
    void OnDisable()
    {
        if (sunray) sunray.SetActive(false);
        IsOpen = false;
    }

    IEnumerator PopIn()
    {
        if (!card) yield break;
        float t = 0f;
        while (t < popDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, popDuration));
            float c1 = 1.70158f, c3 = c1 + 1f;   // ease-out-back: slight overshoot
            float e = 1f + c3 * Mathf.Pow(k - 1f, 3f) + c1 * Mathf.Pow(k - 1f, 2f);
            card.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, 1f, e);
            yield return null;
        }
        card.localScale = Vector3.one;
    }
}