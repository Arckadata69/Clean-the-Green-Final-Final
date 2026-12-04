using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Wipes ALL saved progress: score, high score, caps, currency, almanac unlocks, trophies,
// trash pickup counts, relocked maps... anything stored with PlayerPrefs.
// Hook a "Reset" button to AskErase() (with a confirm panel) or ConfirmErase() (no panel).
public class EraseData : MonoBehaviour
{
    [Header("Optional confirm panel (\"Are you sure?\")")]
    [SerializeField] GameObject confirmPanel;

    [Header("What to erase")]
    [Tooltip("Deletes every PlayerPrefs key (catches anything you forgot to list). Also erases settings like volume.")]
    [SerializeField] bool wipeAllPlayerPrefs = true;
    [Tooltip("Also delete save files (.json .sav .dat .save) in Application.persistentDataPath.")]
    [SerializeField] bool deleteSaveFiles = false;
    [Tooltip("Reload the current scene afterwards so everything shows its reset state.")]
    [SerializeField] bool reloadSceneAfter = true;

    void Awake()
    {
        if (confirmPanel) confirmPanel.SetActive(false);
    }

    // Button 1: opens the confirm panel (or erases right away if none is assigned)
    public void AskErase()
    {
        if (confirmPanel) confirmPanel.SetActive(true);
        else ConfirmErase();
    }

    // Button "Yes"
    public void ConfirmErase()
    {
        EraseAll(wipeAllPlayerPrefs, deleteSaveFiles);
        if (confirmPanel) confirmPanel.SetActive(false);
        if (reloadSceneAfter) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Button "No"
    public void Cancel()
    {
        if (confirmPanel) confirmPanel.SetActive(false);
    }

    public static void EraseAll(bool wipePrefs = true, bool wipeFiles = false)
    {
        if (wipePrefs)
        {
            PlayerPrefs.DeleteAll();   // score, highscore, caps, currency, almanac, picked_*, trophy_*, map unlocks...
        }
        else
        {
            // Safer fallback: only the keys we know about
            PlayerPrefs.DeleteKey("trash_total");
            PlayerPrefs.DeleteKey("player_collectibles");
        }
        PlayerPrefs.Save();

        if (wipeFiles)
        {
            foreach (string ext in new[] { "*.json", "*.sav", "*.dat", "*.save" })
                foreach (string f in Directory.GetFiles(Application.persistentDataPath, ext, SearchOption.AllDirectories))
                    File.Delete(f);
        }

        // Reset values that live in memory (they'd otherwise survive a scene reload)
        SackDisplay.Empty();
    }

#if UNITY_EDITOR
    [MenuItem("Tools/Clean the Green/Erase All Saved Data")]
    static void EditorErase()
    {
        if (EditorUtility.DisplayDialog("Erase all saved data?",
            "This deletes every PlayerPrefs key for this project (score, caps, currency, almanac, map unlocks, trash counts).",
            "Erase", "Cancel"))
        {
            EraseAll(true, false);
            Debug.Log("All saved data erased.");
        }
    }
#endif
}