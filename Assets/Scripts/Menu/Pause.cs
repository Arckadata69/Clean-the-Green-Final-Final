using System;
using UnityEngine;
using UnityEngine.Events;

// Independent pause system. Put on one object in the scene.
// Hook buttons to Pause(), Resume() or Toggle(). Esc / Android Back also toggles it.
public class PauseManager : MonoBehaviour
{
    public static PauseManager Instance { get; private set; }
    public static bool IsPaused { get; private set; }

    // Other scripts can listen: PauseManager.OnPauseChanged += paused => { ... };
    public static event Action<bool> OnPauseChanged;

    [Header("UI (optional)")]
    [Tooltip("Shown while paused (your pause menu).")]
    [SerializeField] GameObject pausePanel;

    [Header("Behaviour")]
    [Tooltip("Esc on keyboard / Back button on Android toggles pause.")]
    [SerializeField] bool toggleWithEscape = true;
    [Tooltip("Pause automatically when the app loses focus (e.g. switching apps on phone).")]
    [SerializeField] bool pauseOnFocusLost = true;
    [Tooltip("Mute/pause all audio while paused.")]
    [SerializeField] bool pauseAudio = true;

    [Header("Events")]
    public UnityEvent onPaused;
    public UnityEvent onResumed;

    float previousTimeScale = 1f;

    void Awake()
    {
        Instance = this;
        IsPaused = false;                 // static values survive play-mode restarts, so reset
        Time.timeScale = 1f;
        if (pausePanel) pausePanel.SetActive(false);
    }

    void Update()
    {
        if (toggleWithEscape && Input.GetKeyDown(KeyCode.Escape)) Toggle();
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && pauseOnFocusLost) Pause();
    }

    void OnDestroy()
    {
        // never leave the game frozen when this object is destroyed (scene change)
        if (Instance == this)
        {
            IsPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
    }

    public void Toggle()
    {
        if (IsPaused) Resume(); else Pause();
    }

    public void Pause()
    {
        if (IsPaused) return;
        IsPaused = true;
        previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        if (pauseAudio) AudioListener.pause = true;
        if (pausePanel) pausePanel.SetActive(true);
        onPaused.Invoke();
        if (OnPauseChanged != null) OnPauseChanged(true);
    }

    public void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;
        Time.timeScale = previousTimeScale;
        if (pauseAudio) AudioListener.pause = false;
        if (pausePanel) pausePanel.SetActive(false);
        onResumed.Invoke();
        if (OnPauseChanged != null) OnPauseChanged(false);
    }
}