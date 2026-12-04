using System;
using UnityEngine;

public class TimerBar : MonoBehaviour
{
    [Header("Timer Settings")]
    [SerializeField] float durationSeconds = 300f; // 5:00
    [SerializeField] bool startOnAwake = true;
    [SerializeField] bool useUnscaledTime = false;

    [Header("Visual Bar")]
    [SerializeField] Transform fillTransform; // Drag Icon(Fill) here
    [SerializeField] Axis shrinkAxis = Axis.Y;
    [SerializeField] bool lockBottomOrLeftEdge = true;

    [Header("Hourglass Icon Animation")]
    [SerializeField] Transform hourglassIcon; // Drag Icon(timer) here
    [SerializeField] bool followFillHeight = true;
    [SerializeField] float iconFillOffset = 0f;     // Extra offset along the shrink axis if needed
    [SerializeField] IconRotateMode rotateMode = IconRotateMode.ContinuousSpin;
    [SerializeField] float rotationSpeed = 90f;       // Degrees/sec for ContinuousSpin, or flip speed
    [SerializeField] float flipIntervalSeconds = 15f; // Used when RotateMode is PeriodicFlip
    [SerializeField] float swingAngle = 20f;          // Used when RotateMode is SwingTilt
    [SerializeField] bool pauseRotationWhenStopped = true;

    public enum Axis { X, Y }
    public enum IconRotateMode { ContinuousSpin, PeriodicFlip, SwingTilt }

    public float RemainingTime { get; private set; }
    public float NormalizedTime => durationSeconds > 0f ? Mathf.Clamp01(RemainingTime / durationSeconds) : 0f;
    public bool IsRunning { get; private set; }
    public bool IsFinished { get; private set; }

    public event Action OnTimerFinished;

    Vector3 baseFillScale;
    Vector3 baseFillLocalPos;
    float spriteWorldLength;

    Vector3 baseIconLocalPos;
    Quaternion baseIconRot;
    float flipTimer;
    float targetFlipZ;
    float swingPhase;

    void Awake()
    {
        if (fillTransform == null)
            fillTransform = transform.Find("Icon(Fill)");

        if (hourglassIcon == null)
            hourglassIcon = transform.Find("Icon(timer)");

        if (fillTransform != null)
        {
            baseFillScale = fillTransform.localScale;
            baseFillLocalPos = fillTransform.localPosition;

            var sr = fillTransform.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
            {
                spriteWorldLength = shrinkAxis == Axis.Y
                    ? sr.sprite.bounds.size.y * baseFillScale.y
                    : sr.sprite.bounds.size.x * baseFillScale.x;
            }
        }

        if (hourglassIcon != null)
        {
            baseIconLocalPos = hourglassIcon.localPosition;
            baseIconRot = hourglassIcon.localRotation;
        }

        ResetTimer(startOnAwake);
    }

    void Update()
    {
        float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

        if (IsRunning && !IsFinished)
        {
            RemainingTime = Mathf.Max(0f, RemainingTime - dt);
            UpdateVisualBar();

            if (RemainingTime <= 0f)
            {
                IsRunning = false;
                IsFinished = true;
                OnTimerFinished?.Invoke();
            }
        }

        if (!pauseRotationWhenStopped || (IsRunning && !IsFinished))
            AnimateHourglass(dt);
    }

    public void StartTimer()
    {
        if (RemainingTime <= 0f)
            RemainingTime = durationSeconds;

        IsFinished = false;
        IsRunning = true;
    }

    public void PauseTimer() => IsRunning = false;

    public void ResetTimer(bool autoStart = true)
    {
        RemainingTime = durationSeconds;
        IsFinished = false;
        IsRunning = autoStart;
        flipTimer = 0f;
        targetFlipZ = 0f;
        swingPhase = 0f;

        if (hourglassIcon != null)
        {
            hourglassIcon.localPosition = baseIconLocalPos;
            hourglassIcon.localRotation = baseIconRot;
        }

        UpdateVisualBar();
    }

    void AnimateHourglass(float dt)
    {
        if (hourglassIcon == null) return;

        switch (rotateMode)
        {
            case IconRotateMode.ContinuousSpin:
                hourglassIcon.Rotate(0f, 0f, -rotationSpeed * dt, Space.Self);
                break;

            case IconRotateMode.PeriodicFlip:
                flipTimer += dt;
                if (flipTimer >= flipIntervalSeconds)
                {
                    flipTimer = 0f;
                    targetFlipZ = Mathf.Repeat(targetFlipZ + 180f, 360f);
                }
                float currentZ = Mathf.MoveTowardsAngle(
                    hourglassIcon.localEulerAngles.z,
                    targetFlipZ,
                    rotationSpeed * dt
                );
                hourglassIcon.localEulerAngles = new Vector3(
                    baseIconRot.eulerAngles.x,
                    baseIconRot.eulerAngles.y,
                    currentZ
                );
                break;

            case IconRotateMode.SwingTilt:
                swingPhase += dt * (rotationSpeed * Mathf.Deg2Rad);
                float angle = Mathf.Sin(swingPhase) * swingAngle;
                hourglassIcon.localRotation = baseIconRot * Quaternion.Euler(0f, 0f, angle);
                break;
        }
    }

    void UpdateVisualBar()
    {
        if (fillTransform == null) return;

        float t = NormalizedTime;
        Vector3 nextScale = baseFillScale;

        if (shrinkAxis == Axis.Y)
            nextScale.y = baseFillScale.y * t;
        else
            nextScale.x = baseFillScale.x * t;

        fillTransform.localScale = nextScale;

        float dropAmount = 0f;
        if (lockBottomOrLeftEdge && spriteWorldLength > 0f)
        {
            dropAmount = (1f - t) * spriteWorldLength * 0.5f;
            Vector3 nextPos = baseFillLocalPos;

            if (shrinkAxis == Axis.Y)
                nextPos.y = baseFillLocalPos.y - dropAmount;
            else
                nextPos.x = baseFillLocalPos.x - dropAmount;

            fillTransform.localPosition = nextPos;
        }

        if (hourglassIcon != null && followFillHeight)
        {
            // When the bar shrinks from both ends (lockBottomOrLeftEdge off), the top edge drops by (1 - t) * full length;
            // when locked at the bottom, the top edge drops by twice the center shift.
            float topDrop = spriteWorldLength > 0f
                ? (1f - t) * spriteWorldLength * (lockBottomOrLeftEdge ? 1f : 0.5f)
                : 0f;

            Vector3 iconPos = baseIconLocalPos;
            if (shrinkAxis == Axis.Y)
                iconPos.y = baseIconLocalPos.y - topDrop + iconFillOffset;
            else
                iconPos.x = baseIconLocalPos.x - topDrop + iconFillOffset;

            hourglassIcon.localPosition = iconPos;
        }
    }
}