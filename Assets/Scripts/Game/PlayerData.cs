using UnityEngine;

// Minimal placeholders so TrashPickup compiles.
// If you already have your own PlayerData / SackDisplay, DELETE this file and use yours.

public static class PlayerData
{
    const string Key = "player_collectibles";

    public static int Collectibles
    {
        get { return PlayerPrefs.GetInt(Key, 0); }
        set { PlayerPrefs.SetInt(Key, value); }
    }
}

public static class SackDisplay
{
    public static int Capacity = 20;   // how much trash the sack holds
    public static int Count { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { Count = 0; }

    // Returns false when the sack is full (trash will shake).
    public static bool TryAdd(TrashEntry entry)
    {
        if (Count >= Capacity) return false;
        Count++;
        return true;
    }

    public static void Empty() { Count = 0; }   // call this when the sack is sold/emptied
}