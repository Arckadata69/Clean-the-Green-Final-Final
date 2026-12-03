using System;
using UnityEngine;

// One in the scene. Counts every pickup and opens the discovery popup.
// Popup shows the first time a trash is picked up, and every time for collectibles.
public class TrashTracker : MonoBehaviour
{
    public static TrashTracker Instance { get; private set; }

    public DiscoveryPopup popup;

    public int TotalPickedUp { get; private set; }

    // Other scripts can listen: TrashTracker.OnPickedUp += entry => { ... };
    public static event Action<TrashEntry> OnPickedUp;
    public event Action<int> OnTotalChanged;

    const string TotalKey = "trash_total";

    void Awake()
    {
        Instance = this;
        TotalPickedUp = PlayerPrefs.GetInt(TotalKey, 0);
    }

    // How many times this specific trash was picked up (uses TrashPickup's "picked_" key).
    public static int GetCount(TrashEntry e)
    {
        return PlayerPrefs.GetInt("picked_" + e.name.Replace(" ", "_").ToLower(), 0);
    }

    public static void Register(TrashEntry entry, bool firstTime)
    {
        if (Instance != null) Instance.RegisterPickup(entry, firstTime);
    }

    void RegisterPickup(TrashEntry entry, bool firstTime)
    {
        TotalPickedUp++;
        PlayerPrefs.SetInt(TotalKey, TotalPickedUp);

        if (OnPickedUp != null) OnPickedUp(entry);
        if (OnTotalChanged != null) OnTotalChanged(TotalPickedUp);

        bool collectible = entry.category == TrashCategory.Collectible;
        if ((firstTime || collectible) && popup != null)
        {
            int number = TrashSpawner.Instance != null ? TrashSpawner.Instance.NumberOf(entry) : 0;
            popup.Show(entry, number);
        }
    }

    [ContextMenu("Reset Total Count")]
    void ResetTotal()
    {
        TotalPickedUp = 0;
        PlayerPrefs.DeleteKey(TotalKey);
    }
}